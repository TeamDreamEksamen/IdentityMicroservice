using IdentityMicroservice.DTOs;
using IdentityMicroservice.Models;
using Microsoft.AspNetCore.Identity;
using MongoDB.Bson;

namespace IdentityMicroservice.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;

    public AuthService(UserManager<ApplicationUser> userManager, ITokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    // Alle kan registrere sig og bliver automatisk Member med status Aktivt
    public async Task<AuthResult> RegisterAsync(RegisterDto dto)
    {
        var existing = await _userManager.FindByEmailAsync(dto.Email);
        if (existing is not null)
        {
            return existing.Status == UserStatus.Afmeldt
                ? AuthResult.Fejl(AuthStatus.BrugerAfmeldt, "Brugeren er afmeldt. Kontakt en administrator for at blive aktiveret igen")
                : AuthResult.Fejl(AuthStatus.EmailFindesAllerede, "Der findes allerede en bruger med den email");
        }

        var user = NyBruger(dto.FullName, dto.Email);
        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return AuthResult.Fejl(AuthStatus.UgyldigInput, result.Errors.Select(e => e.Description));

        await _userManager.AddToRoleAsync(user, Roles.Member);

        var roles = await _userManager.GetRolesAsync(user);
        return AuthResult.MedToken(_tokenService.CreateToken(user, roles));
    }

    // Afmeldte brugere kan ikke logge ind. Samme besked uanset hvad der er galt
    public async Task<AuthResult> LoginAsync(LoginDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);

        if (user is null || user.Status == UserStatus.Afmeldt
            || !await _userManager.CheckPasswordAsync(user, dto.Password))
            return AuthResult.Fejl(AuthStatus.ForkertLogin, "Forkert email eller adgangskode");

        var roles = await _userManager.GetRolesAsync(user);
        return AuthResult.MedToken(_tokenService.CreateToken(user, roles));
    }

    // Kun Trainer og Admin kan oprettes her (kaldes kun af en Admin)
    public async Task<AuthResult> CreateUserAsync(CreateUserDto dto)
    {
        if (dto.Role != Roles.Trainer && dto.Role != Roles.Admin)
            return AuthResult.Fejl(AuthStatus.UgyldigRolle, "Rollen skal være Trainer eller Admin");

        if (await _userManager.FindByEmailAsync(dto.Email) is not null)
            return AuthResult.Fejl(AuthStatus.EmailFindesAllerede, "Der findes allerede en bruger med den email");

        var user = NyBruger(dto.FullName, dto.Email);
        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return AuthResult.Fejl(AuthStatus.UgyldigInput, result.Errors.Select(e => e.Description));

        await _userManager.AddToRoleAsync(user, dto.Role);
        return AuthResult.Oprettet(user.Id.ToString());
    }

    // Skift en brugers status (kaldes kun af en Admin)
    public async Task<AuthResult> UpdateStatusAsync(string id, UserStatus nyStatus, string? currentUserId)
    {
        // En Admin må ikke ændre sin egen status, ellers kan systemet ende uden aktiv Admin
        if (id == currentUserId)
            return AuthResult.Fejl(AuthStatus.KanIkkeAendreEgenStatus, "Du kan ikke ændre din egen status");

        var user = await FindUserAsync(id);
        if (user is null)
            return AuthResult.Fejl(AuthStatus.BrugerFindesIkke, "Brugeren findes ikke");

        if (user.Status == nyStatus)
            return AuthResult.Fejl(AuthStatus.SammeStatus, $"Brugeren har allerede status {nyStatus}");

        user.Status = nyStatus;
        user.StatusChangedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return AuthResult.Fejl(AuthStatus.UgyldigInput, result.Errors.Select(e => e.Description));

        return AuthResult.Ok();
    }

    // Hjælpemetode: laver en ny bruger med status Aktivt
    private static ApplicationUser NyBruger(string fullName, string email) => new()
    {
        UserName = email,
        Email = email,
        FullName = fullName.Trim(),
        Status = UserStatus.Aktivt,
        StatusChangedAt = DateTime.UtcNow
    };

    // Hjælpemetode: et id der ikke er et gyldigt MongoDB-id kan ikke findes
    private async Task<ApplicationUser?> FindUserAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _))
            return null;

        return await _userManager.FindByIdAsync(id);
    }
}