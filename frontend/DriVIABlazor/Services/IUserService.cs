using DriVIABlazor.Dtos;

namespace DriVIABlazor.Services;

// Tier 2: AuthController, /api/auth/register (it's still planned, ill add it in Tier 2)
public interface IUserService
{
    Task<UserDto> RegisterAsync(RegisterRequest request);
}