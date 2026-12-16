using IdentityMicroservice.DTOs;
using IdentityMicroservice.Models;
using IdentityMicroservice.RabbitMQ.Events;
using IdentityMicroservice.RabbitMQ.Producer;
using Microsoft.AspNetCore.Identity;

namespace IdentityMicroservice.Services;

// Identity står kun for login, roller og tokens.
// Medlemmets status (Aktivt, SatPåPause, Afmeldt) ejes af Medlemskab-servicen.
public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly IProducer _producer;


    public AuthService(UserManager<ApplicationUser> userManager, ITokenService tokenService,  IProducer producer)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _producer = producer;
    }

    // Alle kan registrere sig og bliver automatisk Member
    public async Task<AuthResult> RegisterAsync(RegisterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName))
            return AuthResult.Fejl(AuthStatus.UgyldigInput, "Navn skal udfyldes");
        
        if (await _userManager.FindByEmailAsync(dto.Email) is not null)
            return AuthResult.Fejl(AuthStatus.EmailFindesAllerede, "Der findes allerede en bruger med denne email");

        var user = NyBruger(dto.FullName, dto.Email);
        
        //generer MedlemId ved registrering
        user.MedlemId = Guid.NewGuid();
        
        var result = await _userManager.CreateAsync(user, dto.Password);
        
        if (!result.Succeeded)
            return AuthResult.Fejl(AuthStatus.UgyldigInput, result.Errors.Select(e => e.Description));

        var roleResult = await _userManager.AddToRoleAsync(user, Roles.Member);

        if (!roleResult.Succeeded)
            return AuthResult.Fejl(
                AuthStatus.UgyldigInput, roleResult.Errors.Select(e => e.Description));

        var roles = await _userManager.GetRolesAsync(user);

        await _producer.PublishAsync(new Oprettet
        {
            Id = user.Id,
            MedlemsId = user.MedlemId.Value,
            FullName = user.FullName,
        }, "identity-events", "identity.oprettet");
        
        return AuthResult.MedToken(
            _tokenService.CreateToken(user, roles));
    }

    // Samme besked uanset om emailen eller adgangskoden er forkert
    public async Task<AuthResult> LoginAsync(LoginDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);

        if (user is null || !await _userManager.CheckPasswordAsync(user, dto.Password))
        { 
            return AuthResult.Fejl(AuthStatus.ForkertLogin, "Forkert email eller adgangskode");
        }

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
        
        //trainer og admin får ikke MedlemId
        var result = await _userManager.CreateAsync(user, dto.Password);
        
        if (!result.Succeeded)
            return AuthResult.Fejl(AuthStatus.UgyldigInput, result.Errors.Select(e => e.Description));

        var roleResult = await _userManager.AddToRoleAsync(user, dto.Role);

        if (!roleResult.Succeeded)
            return AuthResult.Fejl(AuthStatus.UgyldigInput, roleResult.Errors.Select(e => e.Description));

        return AuthResult.Oprettet(user.Id.ToString());
    }

    //opret ny bruger
    private static ApplicationUser NyBruger(string fullName, string email) => new()
    {
        UserName = email,
        Email = email,
        FullName = fullName.Trim()
    };
}
