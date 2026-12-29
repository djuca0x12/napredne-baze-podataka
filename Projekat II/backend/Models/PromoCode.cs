using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace backend.Models;

public class PromoCode
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("code")]
    public string Code { get; set; } = string.Empty;

    [BsonElement("discountPercentage")]
    public decimal DiscountPercentage { get; set; }

    [BsonElement("validFrom")]
    public DateTime ValidFrom { get; set; }

    [BsonElement("validUntil")]
    public DateTime ValidUntil { get; set; }

    [BsonElement("maxUsage")] // Da li cemo ograniciti korisnike?
    public int MaxUsage { get; set; }

    [BsonElement("currentUsage")]
    public int CurrentUsage { get; set; }

    [BsonElement("isActive")]
    public bool IsActive { get; set; } = true;
}