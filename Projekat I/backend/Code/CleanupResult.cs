namespace AsteroidTracker.Code;

public class CleanupResult
{
    public int DeletedAsteroids { get; set; }
    public int DeletedApproaches { get; set; }
    public List<string> DeletedAsteroidIds { get; set; } = new();
}