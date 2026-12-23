using Microsoft.OpenApi.Any;

namespace AsteroidTracker.Services;

// Ceo proces, od poziva API do upisa u bazu, pokrece automatski
// BackgroundService - klasa za dugotrajne pozadinske operacije

// Preuzmemo asteroide sa NASA API-ja.
// Sacuvamo ih u Neo4j.
// Izracunamo slicnosti između svih parova.
// Sacuvamo ili azuriramo SIMILAR_TO relacije.
// Nakon poziva API-ja, baza se čisti od zastarelih unosa
public class AsteroidBackgroundService : BackgroundService
{
    private readonly SimpleNasaService _nasaService;
    private readonly Neo4jAsteroidRepository _repository;
    private readonly ILogger<AsteroidBackgroundService> _logger;
    private readonly AsteroidSimilarityService _similarityService;
    private readonly RedisCacheService _cache;
    private readonly RedisLeaderboardService _leaderboards;
    private readonly RedisStatisticsService _statistics;

    public AsteroidBackgroundService(
        SimpleNasaService nasaService,
        Neo4jAsteroidRepository repository,
        AsteroidSimilarityService similarityService,
        RedisCacheService cache,
        RedisLeaderboardService leaderboards,
        RedisStatisticsService statistics,
        ILogger<AsteroidBackgroundService> logger)
    {
        _nasaService = nasaService;
        _repository = repository;
        _logger = logger;
        _similarityService = similarityService;
        _cache = cache;
        _statistics = statistics;
        _leaderboards = leaderboards;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogInformation(
                    "Pocinje preuzimanje podataka sa NASA API-ja.");

                // Preuzimamo asteroide za narednih 7 dana.
                var newAsteroids = await _nasaService.GetBasicTodayAsteroidsAsync(stoppingToken);
                var incomingIds = newAsteroids.Select(a => a.Id).Distinct().ToList();

                // Izvlacimo asteroide sa istim ID-em kao pristigli
                var existingBatch = await _repository.GetAsteroidsByIdsAsync(incomingIds);

                // Na osovnu parametara iznad generisemo informacije o tome
                // da li je novi asteroid ili azuriran asteroid u pitanju.
                var (newIds, updatedIds) = FindChanges(newAsteroids, existingBatch);

                // Upisujemo nove asteroide i njihove prilaske.
                await _repository.SaveAsteroidsAsync(newAsteroids);

                // Brisanje zasterelih podataka iz Neo4J-a.
                var cleanup = await _repository.DeleteExpiredAsteroidsAsync();

                // čuva informacije o asteroidima za koje treba da računamo sličnosti
                var affectedIds = newIds // Dodajemo nove astroide
                    .Concat(updatedIds) // Dodajemo azurirane asteroide
                    .Concat(cleanup.DeletedAsteroidIds) // Dodajemo obrisane asteroide
                    .Distinct(StringComparer.Ordinal)  // Uklanja duplikate
                    .ToList();

                var similarityCount = 0;
                // učitavamo sve asteroide iz Neo4J baze, jer u svakom slučaju moramo da izvršimo i update leaderboard-a
                var allAsteroids = await _repository.GetAllAsteroidsAsync();

                // kad smo već povukli celu bazu, prebrojimo PHA...
                var hazardousCount = allAsteroids.Count(a => a.IsHazardous);
                // ...i sačuvamo vrednost u Redis, za brži pristup
                await _statistics.SetHazardousAsteroidCountAsync(hazardousCount);

                // promene pri ažuriranju
                if (affectedIds.Count > 0)
                {
                    // Brisemo slicnosti azuriranih asteroida.
                    await _repository.DeleteSimilaritiesForAsteroidsAsync(affectedIds);

                    // Asteroidi sa kojima cemo porediti dobijenu grupicu asteroida
                    //var allAsteroids = await _repository.GetAllAsteroidsAsync();
                    // Pravimo jedan HashSet da bi smo imali brzo izvrsavanje Contains-a.
                    var affectedSet = affectedIds.ToHashSet(StringComparer.Ordinal);

                    // Racunanje slicnosti.
                    var similarities = _similarityService
                        .CalculateSimilaritiesForAffected(allAsteroids, affectedSet);

                    // Cuvanje SIMILAR_TO grana.
                    await _repository.SaveSimilaritiesAsync(similarities);
                    similarityCount = similarities.Count;

                    // Invalidacija kesa:
                    await _cache.InvalidateAsteroidCacheAsync(affectedIds);

                    // Update LeaderBoard-a mora da se desi u svakom slučaju, izbačen ispod
                    // await _leaderboards.RebuildLeaderboardsAsync(allAsteroids);

                    _logger.LogInformation(
                    "Uspesno obradjeno {NewCount} novih/azuriranih asteroida. " +
                    "Ukupno asteroida u bazi: {TotalCount}. " +
                    "Izracunato slicnosti: {SimilarityCount}.",
                    newAsteroids.Count,
                    allAsteroids.Count,
                    similarities.Count);
                }

                await _leaderboards.RebuildLeaderboardsAsync(allAsteroids);

                _logger.LogInformation(
                    "Ciscenje baze zavrseno. " +
                    "Obrisano asteroida: {DeletedAsteroids}. " +
                    "Obrisano prilazaka: {DeletedApproaches}." +
                    "Izracunato slicnosti: {similarityCount}.",
                    cleanup.DeletedAsteroids,
                    cleanup.DeletedApproaches,
                    similarityCount);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Greska prilikom osvezavanja asteroida.");
            }

            try
            {
                // Sledece osvezavanje za 24 sata.
                await Task.Delay(
                    TimeSpan.FromHours(24),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private static (List<string> NewIds, List<string> UpdatedIds) FindChanges(
    List<AsteroidModel> incoming, List<AsteroidModel> existing)
    {
        // Pravimo recnik gde je key id asteroida, a value ostali podaci o njemu
        var existingById = existing.ToDictionary(a => a.Id);
        var newIds = new List<string>();
        var updatedIds = new List<string>();

        // Proveravamo da li je asteroid star/nov/azuriran.
        foreach (var asteroid in incoming)
        {
            if (!existingById.TryGetValue(asteroid.Id, out var old))
                newIds.Add(asteroid.Id);
            else if (HasChanged(old, asteroid))
                updatedIds.Add(asteroid.Id);
        }

        return (newIds, updatedIds);
    }

    private static bool HasChanged(AsteroidModel old, AsteroidModel current)
    {
        // Proveravamo da li je doslo do promene podataka iz modela Asteroid.
        if (old.Name != current.Name ||
            old.IsHazardous != current.IsHazardous ||
            old.DiameterMinKm != current.DiameterMinKm ||
            old.DiameterMaxKm != current.DiameterMaxKm ||
            old.AbsoluteMagnitude != current.AbsoluteMagnitude)
            return true;

        // Proveravamo da li postoji prilazak koji je nov ili izmenjen.
        // Vraca true ukoliko je doslo do promene nekog prilaska.
        // Vraca false ukoliko nema promena (imamo asteroid u bazi).
        return current.Approaches.Any(p => !old.Approaches.Any(x =>
            x.ApproachId == p.ApproachId &&
            x.Date == p.Date &&
            x.EpochDateCloseApproach == p.EpochDateCloseApproach &&
            x.MissDistance == p.MissDistance &&
            x.RelativeVelocityKps == p.RelativeVelocityKps &&
            x.OrbitingBody == p.OrbitingBody));
    }
}
