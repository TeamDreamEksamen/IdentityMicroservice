using IdentityMicroservice.DTOs;

namespace IdentityMicroservice.Services;

// Hvad der gik galt (eller Ok), så controlleren kan vælge den rigtige statuskode
public enum AuthStatus
{
    Ok,
    EmailFindesAllerede,
    BrugerAfmeldt,
    UgyldigInput,
    ForkertLogin,
    UgyldigRolle,
    BrugerFindesIkke,
    KanIkkeAendreEgenStatus,
    SammeStatus
}

public class AuthResult
{
    public AuthStatus Status { get; private init; }
    public List<string> Errors { get; private init; } = new();
    public AuthResponseDto? Response { get; private init; }   // tokenet ved register og login
    public string? UserId { get; private init; }              // id på en ny bruger
    public bool Succeeded => Status == AuthStatus.Ok;

    public static AuthResult Ok() => new() { Status = AuthStatus.Ok };
    public static AuthResult MedToken(AuthResponseDto response) => new() { Status = AuthStatus.Ok, Response = response };
    public static AuthResult Oprettet(string userId) => new() { Status = AuthStatus.Ok, UserId = userId };
    public static AuthResult Fejl(AuthStatus status, string besked) => new() { Status = status, Errors = new() { besked } };
    public static AuthResult Fejl(AuthStatus status, IEnumerable<string> fejl) => new() { Status = status, Errors = fejl.ToList() };
}