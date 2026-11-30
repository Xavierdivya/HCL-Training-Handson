using PharmacyOrdering.Api.DTOs.Auth;

namespace PharmacyOrdering.Api.Services.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request);
    Task<CurrentUserResponseDto?> GetCurrentUserAsync(string userId);
}
