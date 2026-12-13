using IdentityMicroservice.DTOs;
using IdentityMicroservice.Models;
using IdentityMicroservice.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityMicroservice.Controllers;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    // POST auth/register
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
    {
        var resultat = await _authService.RegisterAsync(dto);
        return resultat.Succeeded ? Ok(resultat.Response) : TilFejlSvar(resultat);
    }

    // POST auth/login
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        var resultat = await _authService.LoginAsync(dto);
        return resultat.Succeeded ? Ok(resultat.Response) : TilFejlSvar(resultat);
    }

    // POST auth/users: kun Admin
    [HttpPost("users")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> CreateUser(CreateUserDto dto)
    {
        var resultat = await _authService.CreateUserAsync(dto);
        return resultat.Succeeded
            ? StatusCode(201, new { id = resultat.UserId, dto.Email, dto.FullName, role = dto.Role })
            : TilFejlSvar(resultat);
    }

    // PUT auth/users/{id}/status: kun Admin
    [HttpPut("users/{id}/status")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> UpdateStatus(string id, UpdateStatusDto dto)
    {
        var currentUserId = User.FindFirst("sub")?.Value;
        var resultat = await _authService.UpdateStatusAsync(id, dto.Status, currentUserId);
        return resultat.Succeeded ? NoContent() : TilFejlSvar(resultat);
    }

    // Oversæt servicens resultat til den rigtige HTTP-statuskode
    private ActionResult TilFejlSvar(AuthResult resultat) => resultat.Status switch
    {
        AuthStatus.EmailFindesAllerede or AuthStatus.BrugerAfmeldt or AuthStatus.SammeStatus
            => Conflict(resultat.Errors),
        AuthStatus.ForkertLogin
            => Unauthorized(resultat.Errors),
        AuthStatus.BrugerFindesIkke
            => NotFound(resultat.Errors),
        AuthStatus.UgyldigInput or AuthStatus.UgyldigRolle or AuthStatus.KanIkkeAendreEgenStatus
            => BadRequest(resultat.Errors),
        _ => StatusCode(500)
    };
}