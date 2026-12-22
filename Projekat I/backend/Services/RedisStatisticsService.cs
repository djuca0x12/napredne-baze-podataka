
using StackExchange.Redis;

namespace WebTemplate.Services;

public class RedisStatisticsService
{
    private readonly IDatabase _database;
    // jedinstveni identifikator svake sesije
    private readonly string _sessionId = Guid.NewGuid().ToString("N");

    public RedisStatisticsService(IConnectionMultiplexer redis)
    {
        _database = redis.GetDatabase();
    }

    // za svako pokretanje aplikacije se generišu zasebni brojači pregleda/pretrage po asteroidima
    // pozivamo ove metode svuda gde nam treba neki od tih Redis ključeva
    private string GetSessionViewsKey(string id) =>
    $"session:{_sessionId}:asteroid:{id}:views";
    private string GetSessionSearchesKey(string id) =>
        $"session:{_sessionId}:asteroid:{id}:searches";

    // Povecanje otvaranja detalja asteroida,
    // Sto automatski treba da poveca i brojac za ukupno otvaranja detalja svih asteroida.
    public async Task IncrementAsteroidViewsAsync(string id)
    {
        await _database.StringIncrementAsync(
             GetSessionViewsKey(id)
         );

        await _database.StringIncrementAsync(
            "stats:totalViews"
        );
    }

    // povećava broj pretraga konkretnog asteroida
    public async Task IncrementAsteroidSearchesAsync(string id)
    {
        await _database.StringIncrementAsync(
            GetSessionSearchesKey(id)
        );
    }

    // povećava ukupan broj uspešnih zahteva za pretragu
    public async Task IncrementTotalSearchesAsync()
    {
        await _database.StringIncrementAsync(
            "stats:totalSearches"
        );
    }

    // pomoćna metoda za čitanje broja pregleda asteroida
    public async Task<long> GetAsteroidViewsAsync(string id)
    {
        var value = await _database.StringGetAsync(
            GetSessionViewsKey(id)
        );

        return value.IsNullOrEmpty ? 0 : (long)value;
    }

    // pomoćna metoda za čitanje broja pretraga asteroida
    public async Task<long> GetAsteroidSearchesAsync(string id)
    {
        var value = await _database.StringGetAsync(
            GetSessionSearchesKey(id)
        );

        return value.IsNullOrEmpty ? 0 : (long)value;
    }

    // za izabrani asteroid vraća broj pregleda i pretraga
    public async Task<AsteroidStatisticsModel> GetAsteroidStatisticsAsync(string id)
    {
        var viewsTask = GetAsteroidViewsAsync(id);
        var searchesTask = GetAsteroidSearchesAsync(id);

        await Task.WhenAll(viewsTask, searchesTask);

        return new AsteroidStatisticsModel
        {
            AsteroidId = id,
            Views = await viewsTask,
            Searches = await searchesTask
        };
    }

    // pomoćna metoda za čitanje ukupnog broja otvaranja detalja
    public async Task<long> GetTotalViewsAsync()
    {
        var value = await _database.StringGetAsync(
            "stats:totalViews"
        );

        return value.IsNullOrEmpty ? 0 : (long)value;
    }

    // pomoćna metoda za čitanje ukupnog broja pretraga    
    public async Task<long> GetTotalSearchesAsync()
    {
        var value = await _database.StringGetAsync(
            "stats:totalSearches"
        );

        return value.IsNullOrEmpty ? 0 : (long)value;
    }

    // ukupna statistika
    public async Task<GlobalStatisticsModel>
    GetGlobalStatisticsAsync()
    {
        var viewsTask = GetTotalViewsAsync();
        var searchesTask = GetTotalSearchesAsync();

        await Task.WhenAll(viewsTask, searchesTask);

        return new GlobalStatisticsModel
        {
            TotalViews = await viewsTask,
            TotalSearches = await searchesTask
        };
    }

    // Redis se koristi i kao brojač za potencijalno opasne asteroide
    public async Task SetHazardousAsteroidCountAsync(int count)
    {
        await _database.StringSetAsync(
           "stats:hazardousAsteroids",
            count
        );
    }

    public async Task<int> GetHazardousAsteroidCountAsync()
    {
        var value = await _database.StringGetAsync(
            "stats:hazardousAsteroids"
        );

        return value.IsNullOrEmpty
            ? 0
            : (int)value;
    }
}
