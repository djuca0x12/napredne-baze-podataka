using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace backend.Models;

public class Reservation
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("guestId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string GuestId { get; set; } = string.Empty;

    [BsonElement("roomId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string RoomId { get; set; } = string.Empty;

    [BsonElement("guestSnapshot")]
    public GuestSnapshot GuestSnapshot { get; set; } = new();

    [BsonElement("roomSnapshot")]
    public RoomSnapshot RoomSnapshot { get; set; } = new();

    [BsonElement("checkIn")]
    public DateTime CheckIn { get; set; }

    [BsonElement("checkOut")]
    public DateTime CheckOut { get; set; }

    [BsonElement("numberOfPeople")]
    public int NumberOfPeople { get; set; }

    [BsonElement("status")]
    // automatski potvrdjena, bez da admin mora da rucno prodje kroz sve i prihvati
    public string Status { get; set; } = "confirmed"; 

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("pricing")]
    public ReservationPricing Pricing { get; set; } = new();

    [BsonElement("promoCode")]
    public PromoCodeSnapshot? PromoCode { get; set; }

    [BsonElement("mealPlan")]
    public MealPlan MealPlan { get; set; } = new();

    [BsonElement("foodOrders")]
    public List<FoodOrderItem> FoodOrders { get; set; } = new();

    [BsonElement("services")]
    public List<ReservationServiceItem> Services { get; set; } = new();

    [BsonElement("paymentMethod")]
    public string PaymentMethod { get; set; } = "card";
}

public class GuestSnapshot
{
    [BsonElement("firstName")]
    public string FirstName { get; set; } = string.Empty;

    [BsonElement("lastName")]
    public string LastName { get; set; } = string.Empty;
}

public class RoomSnapshot
{
    [BsonElement("number")]
    public string Number { get; set; } = string.Empty;

    [BsonElement("category")]
    public string Category { get; set; } = string.Empty;

    [BsonElement("pricePerDay")] // Imamo istu informaciju u Pricing-u, možda izbaciti odavde?
    public decimal PricePerDay { get; set; }
}

public class PromoCodeSnapshot
{
    [BsonElement("code")]
    public string? Code { get; set; }

    [BsonElement("discountPercentage")]
    public decimal DiscountPercentage { get; set; }
}

public class MealPlan
{
    [BsonElement("type")]
    public string Type { get; set; } = string.Empty;

    [BsonElement("pricePerPersonPerDay")]
    public decimal PricePerPersonPerDay { get; set; }

    [BsonElement("numberOfPeople")]
    public int NumberOfPeople { get; set; }
}

public class ReservationPricing
{
    [BsonElement("roomPricePerDay")]
    public decimal RoomPricePerDay { get; set; }

    [BsonElement("numberOfDays")]
    public int NumberOfDays { get; set; }

    [BsonElement("roomTotal")]
    public decimal RoomTotal { get; set; }

    [BsonElement("mealTotal")]
    public decimal MealTotal { get; set; }

    [BsonElement("serviceTotal")]
    public decimal ServiceTotal { get; set; }

    [BsonElement("discount")]
    public decimal Discount { get; set; }

    [BsonElement("total")]
    public decimal Total { get; set; }

    [BsonElement("currency")]
    public string Currency { get; set; } = "RSD";
}

public class FoodOrderItem
{
    [BsonElement("foodItemId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string FoodItemId { get; set; } = string.Empty;

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("quantity")]
    public int Quantity { get; set; }

    [BsonElement("unitPrice")]
    public decimal UnitPrice { get; set; }

    [BsonElement("totalPrice")]
    public decimal TotalPrice { get; set; }

    [BsonElement("orderedAt")]
    public DateTime OrderedAt { get; set; }
}

public class ReservationServiceItem
{
    [BsonElement("serviceId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string ServiceId { get; set; } = string.Empty;

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("quantity")] // npr. 2 puta iskoriscen spa
    public int Quantity { get; set; }

    [BsonElement("unit")]   // npr. usluga korišćena 5 sati
    public string Unit { get; set; } = "usage";

    [BsonElement("unitPrice")]
    public decimal UnitPrice { get; set; }

    [BsonElement("totalPrice")]
    public decimal TotalPrice { get; set; }

    [BsonElement("usedAt")]
    public DateTime UsedAt { get; set; }
}
