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
    [BsonRepresentation(BsonType.String)]
    public RoomCategory Category { get; set; } = RoomCategory.Standard;

    [BsonElement("pricePerDay")]
    public decimal PricePerDay { get; set; }

    [BsonElement("status")]
    [BsonRepresentation(BsonType.String)]
    public RoomStatus Status { get; set; } = RoomStatus.Available;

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

public enum RoomCategory
{
    Standard = 0,
    Deluks = 1,
    Apartman = 2
}

public enum RoomStatus
{
    Available = 0,
    Reserved = 1,
    Occupied = 2,
}