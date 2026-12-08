namespace IdentityMicroservice.Models;

public static class Roles
{
    public const string Member = "Member";
    public const string Trainer = "Trainer";
    public const string Admin = "Admin";

    public static readonly string[] All = { Member, Trainer, Admin };
}