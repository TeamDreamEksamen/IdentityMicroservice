using IdentityMicroservice.DTOs;
using IdentityMicroservice.Models;

namespace IdentityMicroservice.Services;

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(RegisterDto dto);
    Task<AuthResult> LoginAsync(LoginDto dto);
    Task<AuthResult> CreateUserAsync(CreateUserDto dto);
    Task<AuthResult> UpdateStatusAsync(string id, UserStatus nyStatus, string? currentUserId);
}