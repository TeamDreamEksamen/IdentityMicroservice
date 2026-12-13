using AspNetCore.Identity.Mongo.Model;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace IdentityMicroservice.Models;

[BsonIgnoreExtraElements]   // ignorér gamle felter på brugere der allerede ligger i databasen
public class ApplicationUser : MongoUser
{
    public string FullName { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.String)]   // gem som "SatPaaPause" i MongoDB i stedet for et tal
    public UserStatus Status { get; set; } = UserStatus.Aktivt;

    public DateTime? StatusChangedAt { get; set; }
}