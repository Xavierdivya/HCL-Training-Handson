
using ECommerceAPI.DTOs.Auth;

namespace ECommerceAPI.Services;

public interface IAuthService
{
    Task<bool> RegisterAsync(RegisterRequest request);

    Task<AuthResponse?> LoginAsync(LoginRequest request);
}
