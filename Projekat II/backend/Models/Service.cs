using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace backend.Models;

public class Service
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("type")] // može da postane enumeracija: spa, fitness, kindergarten
    public string Type { get; set; } = string.Empty;

    [BsonElement("price")]
    public decimal Price { get; set; }

    [BsonElement("unit")] // Naplacuje se po satu, danu...?
    public string Unit { get; set; } = "usage";

    [BsonElement("capacity")]
    public int Capacity { get; set; }

    [BsonElement("available")]
    public bool Available { get; set; } = true;

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;
}