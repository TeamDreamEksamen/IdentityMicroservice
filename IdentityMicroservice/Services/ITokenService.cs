using IdentityMicroservice.DTOs;
using IdentityMicroservice.Models;

namespace IdentityMicroservice.Services;

public interface ITokenService
{
    AuthResponseDto CreateToken(ApplicationUser user, IList<string> roles);
}