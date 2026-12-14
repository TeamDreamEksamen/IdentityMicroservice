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

        // Claims: oplysningerne der står inde i tokenet
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),        // brugerens id (Guid) = MedlemsID i de andre services
            new("name", user.FullName),                                   // brugerens navn
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())  // unikt id for selve tokenet
        };

        //MedlemId tilføjes kun, hvis brugeren har et
        if (user.MedlemId.HasValue)
        {
            claims.Add(new Claim(
                "MedlemId", user.MedlemId.Value.ToString()));
        }
        
        // Én "role"-claim pr. rolle brugeren har
        claims.AddRange(roles.Select(role => new Claim("role", role)));

        // Signér tokenet med den hemmelige nøgle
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
            MedlemId = user.MedlemId,
            FullName = user.FullName,
            Roles = roles.ToList()
        };
    }
}
