using AsteroidTracker.Services;

namespace AsteroidTracker.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LeaderboardController : ControllerBase
{
    private readonly RedisLeaderboardService _leaderboards;
    private readonly RedisCacheService _cache;
    private readonly Neo4jAsteroidRepository _repository;
    private readonly ILogger<LeaderboardController> _logger;

    public LeaderboardController(
        RedisLeaderboardService leaderboards,
        RedisCacheService cache,
        Neo4jAsteroidRepository repository,
        ILogger<LeaderboardController> logger)
    {
        _leaderboards = leaderboards;
        _cache = cache;
        _repository = repository;
        _logger = logger;
    }

    [HttpGet("largest")]
    public async Task<ActionResult<List<LeaderboardAsteroidModel>>> GetLargest(int count = 10)
    {
        if (count < 1 || count > 100)
            return BadRequest("Count must be between 1 and 100.");

        var entries = await _leaderboards.GetLargestLeaderboardAsync(count);

        return Ok(await MapEntriesAsync(entries, "diameter"));
    }

    [HttpGet("fastest")]
    public async Task<ActionResult<List<LeaderboardAsteroidModel>>> GetFastest(int count = 10)
    {
        if (count < 1 || count > 100)
            return BadRequest("Count must be between 1 and 100.");

        var entries = await _leaderboards.GetFastestLeaderboardAsync(count);

        return Ok(await MapEntriesAsync(entries, "speed"));
    }

    [HttpPost("TestMethod")]
    public async Task<ActionResult> TestMethod()
    {
        const double boostedSpeed = 999;

        var entries = await _leaderboards.GetFastestLeaderboardAsync(10);
        if (entries.Length < 2)
            return BadRequest("There must be at least 2 asteroids in this leaderboard category!");

        int middleIndex = entries.Length / 2;
        string targetId = entries[middleIndex].Element.ToString();
        
        var allAsteroids = await _cache.GetAsync<List<AsteroidModel>>("asteroids:all");

        if(allAsteroids == null)
        {
            allAsteroids = await _repository.GetAllAsteroidsAsync();
            await _cache.SetAsync("asteroids:all", allAsteroids, TimeSpan.FromMinutes(30));
            _logger.LogInformation("Podaci procitani iz baze i upisani u kes");
        }

        _logger.LogInformation("Podaci procitani iz kesa.");

        var asteroid = allAsteroids.FirstOrDefault(a => a.Id == targetId);

        if (asteroid == null)
            return BadRequest($"Asteroid with id {targetId} not found");

        var fastestApproach = asteroid.Approaches            
            .MaxBy(a => a.RelativeVelocityKps);

        if (fastestApproach == null)
            return BadRequest($"Fastest approach for asteroid with id {targetId} not found");

        fastestApproach.RelativeVelocityKps = boostedSpeed;

        await _leaderboards.RebuildLeaderboardsAsync(allAsteroids);

        return Ok($"Leaderboard updated. Asteroid {targetId} boosted to {boostedSpeed}.");
    }

    [HttpGet("closest")]
    public async Task<ActionResult<List<LeaderboardAsteroidModel>>> GetClosest(int count = 10)
    {
        if (count < 1 || count > 100)
            return BadRequest("Count must be between 1 and 100.");

        var entries = await _leaderboards.GetClosestLeaderboardAsync(count);

        return Ok(await MapEntriesAsync(entries, "distance"));
    }


    [HttpGet("magnitude")]
    public async Task<ActionResult<List<LeaderboardAsteroidModel>>> GetMagnitude(int count = 10)
    {
        if (count < 1 || count > 100)
            return BadRequest("Count must be between 1 and 100.");

        var entries = await _leaderboards.GetMagnitudeLeaderboardAsync(count);

        return Ok(await MapEntriesAsync(entries, "magnitude"));
    }


    private async Task<List<LeaderboardAsteroidModel>> MapEntriesAsync(StackExchange.Redis.SortedSetEntry[] entries, string rankingType)
    {
        var result = new List<LeaderboardAsteroidModel>();

        // Redis je već sortirao asteroide
        foreach (var entry in entries)
        {
            string asteroidId = entry.Element.ToString();

            // prvo proveravamo keš
            string cacheKey = $"asteroid:{asteroidId}";

            var asteroid = await _cache.GetAsync<AsteroidModel>(cacheKey);

            if (asteroid == null)
            {
                // promašaj keša: čitamo iz Neo4j baze podataka
                asteroid = await _repository.GetAsteroidByIdAsync(asteroidId);

                if (asteroid == null)
                {
                    _logger.LogWarning(
                        "Asteroid {AsteroidId} from leaderboard was not found.",
                        asteroidId);

                    continue;
                }

                await _cache.SetAsync(
                    cacheKey,
                    asteroid,
                    TimeSpan.FromMinutes(30));

                _logger.LogInformation(
                    "Asteroid {AsteroidId} loaded from Neo4j and cached.",
                    asteroidId);
            }
            else
            {
                _logger.LogInformation(
                    "Asteroid {AsteroidId} loaded from Redis cache.",
                    asteroidId);
            }

            var approaches = asteroid.Approaches ?? new List<ApproachModel>();

            // datum prilaska ne mora biti samo jedan, uzimamo najbliži za prikaz
            var nextApproach = approaches
                .Select(a => new
                {
                    Approach = a,
                    // parsiranje datuma (string -> datetime)
                    ParsedDate = DateTime.TryParse(a.Date, out var date) ? date : (DateTime?)null
                })
                .Where(x => x.ParsedDate.HasValue &&
                            x.ParsedDate.Value.Date >= DateTime.UtcNow.Date)
                .OrderBy(x => x.ParsedDate)
                .FirstOrDefault();

            var fastest = approaches
                .Where(a => double.IsFinite(a.RelativeVelocityKps))
                .MaxBy(a => a.RelativeVelocityKps);

            var closest = approaches
                .Where(a => double.IsFinite(a.MissDistance))
                .MinBy(a => a.MissDistance);

            double diameter = asteroid.DiameterMaxKm;
            double speed = fastest?.RelativeVelocityKps ?? 0;
            double distance = closest?.MissDistance ?? 0;
            double magnitude = asteroid.AbsoluteMagnitude;

            switch (rankingType)
            {
                case "diameter":
                    diameter = entry.Score;
                    break;

                case "speed":
                    speed = entry.Score;
                    break;

                case "distance":
                    distance = entry.Score;
                    break;

                case "magnitude":
                    magnitude = entry.Score;
                    break;
            }

            result.Add(new LeaderboardAsteroidModel
            {
                Id = asteroid.Id,
                Name = asteroid.Name,
                SpeedKmS = speed,
                DiameterKm = diameter,
                MissDistanceKm = distance,
                AbsoluteMagnitude = magnitude,
                Hazardous = asteroid.IsHazardous,
                ApproachDate = nextApproach?.ParsedDate
            });
        }

        return result;
    }
}
