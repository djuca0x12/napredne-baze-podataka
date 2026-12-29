using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace backend.Models;

public class Room
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    // Sa podesavanjima iznad, automatski se generise prilikom upisa
    // tako da u POST metodi ne prosledjujemo Id ili saljemo Id=null.
    public string? Id { get; set; } 

    [BsonElement("roomNumber")] // Eksplicitno kaze kako ce property u dokumentu da se zove
    public int RoomNumber { get; set; }

    [BsonElement("capacity")]
    public int Capacity { get; set; }

    [BsonElement("category")]
    public string Category { get; set; } = string.Empty;

    [BsonElement("pricePerDay")]
    public decimal PricePerDay { get; set; }

    [BsonElement("status")]
    public string Status { get; set; } = "available";

    [BsonElement("floor")]
    public int Floor { get; set; }

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;

    [BsonElement("bedCount")]
    public int BedCount { get; set; }

    [BsonElement("hasKitchen")]
    public bool HasKitchen { get; set; }

    [BsonElement("hasTerrace")]
    public bool HasTerrace { get; set; }
}