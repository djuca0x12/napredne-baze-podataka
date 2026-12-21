namespace AsteroidTracker.Code;

// Metoda koja vrsi upis u Neo4J bazu vraca informacije
// o tome koji asteroid je nov, a kome su promenjeni podaci
// da bi smo te informacije posle iskoristili prilikom
// pronalaska kandidata za racunanje slicnosti.
public class SaveAsteroidsResult
{
    public List<string> NewIds { get; set; } = new();
    public List<string> UpdatedIds { get; set; } = new();
}