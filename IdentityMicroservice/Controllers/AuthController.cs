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
    private readonly  ILogger<AuthController> _logger;

    public AuthController(IAuthService authService,  ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
        
        var hostName = System.Net.Dns.GetHostName();
        var ips = System.Net.Dns.GetHostAddresses(hostName);
        var ipAddr = ips.First().MapToIPv4().ToString();
        _logger.LogInformation(1, $"IdentityMicroService svarer fra: {ipAddr}");
    }

    // POST auth/register
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
    {
        var resultat = await _authService.RegisterAsync(dto);
        _logger.LogInformation($"IdentityService har registreret: {dto.Email}");
        return resultat.Succeeded ? Ok(resultat.Response) : TilFejlSvar(resultat);
    }

    // POST auth/login
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        var resultat = await _authService.LoginAsync(dto);
        _logger.LogInformation($"IdentityService har logget: {dto.Email} ind.");
        return resultat.Succeeded ? Ok(resultat.Response) : TilFejlSvar(resultat);
    }

    // POST auth/users: kun Admin kan oprette Trainers og Admins
    [HttpPost("users")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> CreateUser(CreateUserDto dto)
    {
        var resultat = await _authService.CreateUserAsync(dto);
        return resultat.Succeeded
            ? StatusCode(201, new { id = resultat.UserId, dto.Email, dto.FullName, role = dto.Role })
            : TilFejlSvar(resultat);
    }

    // GET auth/me: viser hvad der står i tokenet. Kræver blot et gyldigt token
    // (svarer til TestController i læringsguide M10.03)
    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        return Ok(new
        {
            id = User.FindFirst("sub")?.Value,
            medlemId = User.FindFirst("MedlemId")?.Value,
            name = User.FindFirst("name")?.Value,
            roles = User.FindAll("role").Select(c => c.Value)
        });
    }

    // Oversæt servicens resultat til den rigtige HTTP-statuskode
    private ActionResult TilFejlSvar(AuthResult resultat) => resultat.Status switch
    {
        AuthStatus.EmailFindesAllerede => Conflict(resultat.Errors),
        AuthStatus.ForkertLogin => Unauthorized(resultat.Errors),
        AuthStatus.UgyldigInput or AuthStatus.UgyldigRolle => BadRequest(resultat.Errors),
        _ => StatusCode(500)
    };
}
