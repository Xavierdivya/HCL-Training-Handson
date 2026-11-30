using PharmacyOrdering.Api.DTOs.Users;

namespace PharmacyOrdering.Api.Services.Interfaces;

public interface IUserService
{
    Task<List<UserResponseDto>> GetUsersAsync(string? role = null);
    Task<UserResponseDto> CreatePharmacistAsync(CreatePharmacistRequestDto request);
    Task<UserResponseDto?> UpdateUserStatusAsync(string targetUserId, string currentAdminId, bool isActive);
    Task<UserResponseDto?> AssignRoleAsync(string targetUserId, string currentAdminId, string role);
}
