using IdentityMicroservice.DTOs;
using IdentityMicroservice.Models;
using IdentityMicroservice.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;

namespace IdentityMicroservice.Controllers;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;

    public AuthController(UserManager<ApplicationUser> userManager, ITokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    // POST auth/register: alle kan registrere sig og bliver automatisk Member med status Aktivt
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
    {
        var existing = await _userManager.FindByEmailAsync(dto.Email);
        if (existing is not null)
        {
            return existing.Status == UserStatus.Afmeldt
                ? Conflict("Brugeren er afmeldt. Kontakt en administrator for at blive aktiveret igen")
                : Conflict("Der findes allerede en bruger med den email");
        }

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FullName = dto.FullName.Trim(),
            Status = UserStatus.Aktivt,
            StatusChangedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return BadRequest(result.Errors.Select(e => e.Description));

        await _userManager.AddToRoleAsync(user, Roles.Member);

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(_tokenService.CreateToken(user, roles));
    }

    // POST auth/login: returnerer et JWT-token
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);

        // Afmeldte brugere kan ikke logge ind. Samme besked som ved forkert adgangskode
        if (user is null || user.Status == UserStatus.Afmeldt
            || !await _userManager.CheckPasswordAsync(user, dto.Password))
            return Unauthorized("Forkert email eller adgangskode");

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(_tokenService.CreateToken(user, roles));
    }

    // POST auth/users: kun Admin kan oprette Trainers og Admins
    [HttpPost("users")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> CreateUser(CreateUserDto dto)
    {
        if (dto.Role != Roles.Trainer && dto.Role != Roles.Admin)
            return BadRequest("Rollen skal være Trainer eller Admin");

        if (await _userManager.FindByEmailAsync(dto.Email) is not null)
            return Conflict("Der findes allerede en bruger med den email");

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FullName = dto.FullName.Trim(),
            Status = UserStatus.Aktivt,
            StatusChangedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return BadRequest(result.Errors.Select(e => e.Description));

        await _userManager.AddToRoleAsync(user, dto.Role);

        return StatusCode(201, new { id = user.Id.ToString(), user.Email, user.FullName, role = dto.Role });
    }

    // PUT auth/users/{id}/status: kun Admin kan ændre en brugers status
    [HttpPut("users/{id}/status")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> UpdateStatus(string id, UpdateStatusDto dto)
    {
        // en Admin må ikke ændre sin egen status, ellers kan systemet ende uden aktiv Admin
        if (id == User.FindFirst("sub")?.Value)
            return BadRequest("Du kan ikke ændre din egen status");

        var user = await FindUserAsync(id);
        if (user is null)
            return NotFound("Brugeren findes ikke");

        if (user.Status == dto.Status)
            return Conflict($"Brugeren har allerede status {dto.Status}");

        user.Status = dto.Status;
        user.StatusChangedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(result.Errors.Select(e => e.Description));

        return NoContent();
    }

    // et id der ikke er et gyldigt MongoDB-id kan ikke findes
    private async Task<ApplicationUser?> FindUserAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _))
            return null;

        return await _userManager.FindByIdAsync(id);
    }
}