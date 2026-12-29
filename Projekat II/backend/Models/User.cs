using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace backend.Models;

public class User
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("firstName")]
    public string FirstName { get; set; } = string.Empty;

    [BsonElement("lastName")]
    public string LastName { get; set; } = string.Empty;

    [BsonElement("passwordHash")]
    public string PasswordHash { get; set; } = string.Empty;

    [BsonElement("isStaff")]
    public bool IsStaff { get; set; }

    [BsonElement("jmbgEncrypted")]
    public string JmbgEncrypted { get; set; } = string.Empty;

    [BsonElement("jmbgHash")]
    public string JmbgHash { get; set; } = string.Empty;

    [BsonElement("passportNumber")]
    public string PassportNumber { get; set; } = string.Empty;

    [BsonElement("dateOfBirth")]
    public DateTime DateOfBirth { get; set; }

    [BsonElement("address")]
    public Address Address { get; set; } = new();

    [BsonElement("contact")]
    public ContactInfo Contact { get; set; } = new();

    // Da li je dovoljno da cuvamo nesto za ovo u rezervaciji?
    //[BsonElement("paymentMethods")]
    //public List<PaymentMethodInfo> PaymentMethods { get; set; } = new();
}

public class Address
{
    [BsonElement("street")]
    public string Street { get; set; } = string.Empty;

    [BsonElement("city")]
    public string City { get; set; } = string.Empty;

    [BsonElement("country")]
    public string Country { get; set; } = string.Empty;
}

public class ContactInfo
{
    [BsonElement("phone")]
    public string Phone { get; set; } = string.Empty;

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;
}