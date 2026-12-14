using AspNetCore.Identity.Mongo.Model;
using MongoDB.Bson.Serialization.Attributes;

namespace IdentityMicroservice.Models;

// Brugeren har et Guid som id, så det kan bruges direkte som
// MedlemsID i Medlemskab og Progression, og som MedlemsId/TrænerId i Hold.
[BsonIgnoreExtraElements]   // ignorér gamle felter på brugere der allerede ligger i databasen
public class ApplicationUser : MongoUser<Guid>
{
    public ApplicationUser()
    {
        Id = Guid.NewGuid();
    }
    
    public Guid? MedlemId { get; set; }

    public string FullName { get; set; } = string.Empty;
}
