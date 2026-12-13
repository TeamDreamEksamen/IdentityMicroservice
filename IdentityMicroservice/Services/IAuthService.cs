using IdentityMicroservice.DTOs;

namespace IdentityMicroservice.Services;

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(RegisterDto dto);
    Task<AuthResult> LoginAsync(LoginDto dto);
    Task<AuthResult> CreateUserAsync(CreateUserDto dto);
}
