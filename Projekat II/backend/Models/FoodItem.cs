using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace backend.Models;

public enum FoodCategory
{
    Food,
    Beverage
}

public enum StockStatus
{
    Available,
    LowStock,
    Expired
}

public enum MealType
{
    Breakfast,
    Lunch,
    Dinner
}

public class FoodItem
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;

    [BsonElement("category")]
    [BsonRepresentation(BsonType.String)]
    public FoodCategory Category { get; set; }

    [BsonElement("purchasePrice")]
    public decimal PurchasePrice { get; set; }

    [BsonElement("sellingPrice")]
    public decimal? SellingPrice { get; set; } 

    [BsonElement("purchaseDate")]
    public DateTime PurchaseDate { get; set; }

    [BsonElement("expirationDate")]
    public DateTime ExpirationDate { get; set; }

    [BsonElement("stockStatus")]
    [BsonRepresentation(BsonType.String)] // Indikator adminu da je potrebno da nesto naruci?
    public StockStatus StockStatus { get; set; }

    [BsonElement("isAvailable")]  // Da li mozemo onda ovo da izbacimo?
    public bool IsAvailable { get; set; }

    [BsonElement("mealTypes")]
    [BsonRepresentation(BsonType.String)]
    public List<MealType> MealTypes { get; set; } = new();

    [BsonElement("isActive")]
    public bool IsActive { get; set; } = true;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("updatedAt")]  // Da li nam je ovo potrebno?
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}