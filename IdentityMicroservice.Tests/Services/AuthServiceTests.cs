using IdentityMicroservice.DTOs;
using IdentityMicroservice.Models;
using IdentityMicroservice.RabbitMQ.Producer;
using IdentityMicroservice.Services;
using Microsoft.AspNetCore.Identity;
using Moq;
using NUnit.Framework;

namespace IdentityMicroservice.Tests.Services;

[TestFixture]
public class AuthServiceTests
{
    private Mock<UserManager<ApplicationUser>> _userManager = null!;
    private Mock<ITokenService> _tokenService = null!;
    private AuthService _service = null!;
    private Mock<IProducer> _producer;

    [SetUp]
    public void SetUp()
    {
        // UserManager kræver en "store" i sin constructor. Vi giver den en falsk en
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManager = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        _tokenService = new Mock<ITokenService>();
        _tokenService
            .Setup(t => t.CreateToken(It.IsAny<ApplicationUser>(), It.IsAny<IList<string>>()))
            .Returns(new AuthResponseDto { Token = "test-token" });
        
        _producer = new Mock<IProducer>();

        _service = new AuthService(_userManager.Object, _tokenService.Object, _producer.Object);
    }

    [Test]
    public async Task Register_NyBruger_FaarRollenMember()
    {
        // Arrange: emailen findes ikke, og oprettelsen lykkes
        _userManager.Setup(u => u.FindByEmailAsync("ny@fitlife.dk")).ReturnsAsync((ApplicationUser?)null);
        _userManager.Setup(u => u.CreateAsync(It.IsAny<ApplicationUser>(), "Test123!")).ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(u => u.AddToRoleAsync(It.IsAny<ApplicationUser>(), Roles.Member)).ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(u => u.GetRolesAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(new List<string> { Roles.Member });

        // Act
        var resultat = await _service.RegisterAsync(new RegisterDto
        {
            FullName = "Ny Bruger", Email = "ny@fitlife.dk", Password = "Test123!"
        });

        // Assert
        Assert.That(resultat.Status, Is.EqualTo(AuthStatus.Ok));
        _userManager.Verify(u => u.AddToRoleAsync(It.IsAny<ApplicationUser>(), Roles.Member), Times.Once);
    }

    [Test]
    public async Task Login_ForkertAdgangskode_Afvises()
    {
        // Arrange: brugeren findes, men adgangskoden er forkert
        var bruger = new ApplicationUser { Email = "medlem@fitlife.dk", FullName = "Test Medlem" };
        _userManager.Setup(u => u.FindByEmailAsync("medlem@fitlife.dk")).ReturnsAsync(bruger);
        _userManager.Setup(u => u.CheckPasswordAsync(bruger, It.IsAny<string>())).ReturnsAsync(false);

        // Act
        var resultat = await _service.LoginAsync(new LoginDto { Email = "medlem@fitlife.dk", Password = "Forkert123!" });

        // Assert: afvist, og der bliver ikke lavet noget token
        Assert.That(resultat.Status, Is.EqualTo(AuthStatus.ForkertLogin));
        _tokenService.Verify(t => t.CreateToken(It.IsAny<ApplicationUser>(), It.IsAny<IList<string>>()), Times.Never);
    }

    [Test]
    public async Task CreateUser_RollenMember_Afvises()
    {
        // Act: en Admin prøver at oprette en Member
        var resultat = await _service.CreateUserAsync(new CreateUserDto
        {
            FullName = "Test", Email = "ny@fitlife.dk", Password = "Test123!", Role = Roles.Member
        });

        // Assert: afvist, og der bliver ikke oprettet nogen bruger
        Assert.That(resultat.Status, Is.EqualTo(AuthStatus.UgyldigRolle));
        _userManager.Verify(u => u.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }
    
    [Test]
    public async Task Register_TomtNavn_Afvises()
    {
        // Arrange: alt andet er gyldigt, så den eneste grund til afvisning er navnet
        _userManager.Setup(u => u.FindByEmailAsync("tomtnavn@fitlife.dk")).ReturnsAsync((ApplicationUser?)null);
        _userManager.Setup(u => u.CreateAsync(It.IsAny<ApplicationUser>(), "Test123!")).ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(u => u.AddToRoleAsync(It.IsAny<ApplicationUser>(), Roles.Member)).ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(u => u.GetRolesAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(new List<string> { Roles.Member });

        // Act: navnet består kun af mellemrum
        var resultat = await _service.RegisterAsync(new RegisterDto
        {
            FullName = "   ", Email = "tomtnavn@fitlife.dk", Password = "Test123!"
        });

        // Assert: afvist, og brugeren bliver aldrig oprettet
        Assert.That(resultat.Status, Is.EqualTo(AuthStatus.UgyldigInput));
        _userManager.Verify(u => u.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }
}
