using System.IdentityModel.Tokens.Jwt;
using System.Text;
using IdentityMicroservice.Configuration;
using IdentityMicroservice.Models;
using IdentityMicroservice.Services;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NUnit.Framework;

namespace IdentityMicroservice.Tests.Services;

[TestFixture]
public class TokenServiceTests
{
    private const string GyldigNoegle = "Test-noegle-der-er-mindst-32-tegn-lang!!";
    private TokenService _tokenService = null!;
    private ApplicationUser _user = null!;

    [SetUp]
    public void SetUp()
    {
        var settings = new JwtSettings
        {
            Key = GyldigNoegle,
            Issuer = "FitLife.Identity",
            Audience = "FitLife",
            ExpiryMinutes = 60
        };
        _tokenService = new TokenService(Options.Create(settings));
        _user = new ApplicationUser
        {
            FullName = "Test Medlem",
            Email = "medlem@fitlife.dk",
            UserName = "medlem@fitlife.dk"
        };
    }

    [Test]
    public void CreateToken_IndeholderGuidIdNavnOgRolle()
    {
        // Act
        var resultat = _tokenService.CreateToken(_user, new List<string> { Roles.Member });
        var token = new JwtSecurityTokenHandler().ReadJwtToken(resultat.Token);

        // Assert: sub er et Guid, så de andre services kan bruge det som MedlemsID
        Assert.Multiple(() =>
        {
            Assert.That(token.Subject, Is.EqualTo(_user.Id.ToString()));
            Assert.That(Guid.TryParse(token.Subject, out _), Is.True);
            Assert.That(token.Claims.First(c => c.Type == "name").Value, Is.EqualTo("Test Medlem"));
            Assert.That(token.Claims.First(c => c.Type == "role").Value, Is.EqualTo(Roles.Member));
        });
    }

    [Test]
    public void CreateToken_UdloeberEfter60Minutter()
    {
        var foer = DateTime.UtcNow;

        var resultat = _tokenService.CreateToken(_user, new List<string> { Roles.Member });

        Assert.That(resultat.ExpiresAt, Is.EqualTo(foer.AddMinutes(60)).Within(TimeSpan.FromSeconds(5)));
    }

    [Test]
    public void CreateToken_AfvisesMedForkertNoegle()
    {
        // Arrange
        var resultat = _tokenService.CreateToken(_user, new List<string> { Roles.Member });
        var parametre = new TokenValidationParameters
        {
            ValidIssuer = "FitLife.Identity",
            ValidAudience = "FitLife",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes("En-helt-anden-noegle-som-ogsaa-er-lang-nok!"))
        };

        // Act + Assert: signaturen passer ikke, så tokenet skal afvises
        Assert.Catch<SecurityTokenException>(() =>
            new JwtSecurityTokenHandler().ValidateToken(resultat.Token, parametre, out _));
    }
}
