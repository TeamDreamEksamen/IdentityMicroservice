using AspNetCore.Identity.Mongo.Model;

namespace IdentityMicroservice.Models;

// Rollerne (Member, Trainer, Admin) har også et Guid som id, ligesom brugerne
public class ApplicationRole : MongoRole<Guid>
{
    public ApplicationRole()
    {
        Id = Guid.NewGuid();
    }

    public ApplicationRole(string name) : this()
    {
        Name = name;
    }
}
