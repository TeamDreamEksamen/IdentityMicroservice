using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using IdentityMicroservice.Configuration;
using IdentityMicroservice.DTOs;
using IdentityMicroservice.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace IdentityMicroservice.Services;

public class TokenService : ITokenService
{
    private readonly JwtSettings _settings;

    public TokenService(IOptions<JwtSettings> options)
    {
        _settings = options.Value;
    }

    public AuthResponseDto CreateToken(ApplicationUser user, IList<string> roles)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(_settings.ExpiryMinutes);

        // claims: oplysningerne der står inde i tokenet
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),        // brugerens id
            new("name", user.FullName),                                   // brugerens navn
            new("status", user.Status.ToString()),                        // Aktivt, SatPaaPause eller Afmeldt
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())  // unikt id for selve tokenet
        };

        // "role"-claim pr. rolle brugeren har
        claims.AddRange(roles.Select(role => new Claim("role", role)));

        // hemmelige nøgle
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        return new AuthResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAt = expiresAt,
            UserId = user.Id.ToString(),
            FullName = user.FullName,
            Roles = roles.ToList(),
            Status = user.Status.ToString()
        };
    }
}