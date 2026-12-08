using AspNetCore.Identity.Mongo.Model;

namespace IdentityMicroservice.Models;

public class ApplicationUser : MongoUser
{
    public string FullName { get; set; } = string.Empty;
}