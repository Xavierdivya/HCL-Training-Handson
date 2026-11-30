using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmacyOrdering.Api.DTOs.Users;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Services.Implementations;

public class UserService : IUserService
{
    private static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admin", "Pharmacist", "Customer"
    };

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<List<UserResponseDto>> GetUsersAsync(string? role = null)
    {
        List<ApplicationUser> users;
        if (!string.IsNullOrWhiteSpace(role))
        {
            users = (await _userManager.GetUsersInRoleAsync(role.Trim())).ToList();
        }
        else
        {
            users = await _userManager.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
        }

        var result = new List<UserResponseDto>(users.Count);
        foreach (var user in users.OrderByDescending(u => u.CreatedAt))
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(new UserResponseDto
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                Role = roles.FirstOrDefault() ?? string.Empty,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            });
        }

        return result;
    }

    public async Task<UserResponseDto> CreatePharmacistAsync(CreatePharmacistRequestDto request)
    {
        var email = request.Email.Trim();
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing != null)
            throw new InvalidOperationException("An account with this email already exists.");

        if (!await _roleManager.RoleExistsAsync("Pharmacist"))
            await _roleManager.CreateAsync(new IdentityRole("Pharmacist"));

        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            Email = email,
            UserName = email,
            PhoneNumber = request.PhoneNumber?.Trim(),
            EmailConfirmed = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            throw new ArgumentException(string.Join(", ", createResult.Errors.Select(e => e.Description)));

        var roleResult = await _userManager.AddToRoleAsync(user, "Pharmacist");
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            throw new InvalidOperationException(string.Join(", ", roleResult.Errors.Select(e => e.Description)));
        }

        return new UserResponseDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Role = "Pharmacist",
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<UserResponseDto?> UpdateUserStatusAsync(string targetUserId, string currentAdminId, bool isActive)
    {
        var user = await _userManager.FindByIdAsync(targetUserId);
        if (user == null)
            return null;

        if (targetUserId == currentAdminId && !isActive)
            throw new InvalidOperationException("Administrators cannot deactivate their own active account.");

        user.IsActive = isActive;
        await _userManager.UpdateAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        return new UserResponseDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Role = roles.FirstOrDefault() ?? string.Empty,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<UserResponseDto?> AssignRoleAsync(string targetUserId, string currentAdminId, string role)
    {
        var normalizedRole = AllowedRoles.FirstOrDefault(r => r.Equals(role.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException("Invalid role. Allowed roles: Admin, Pharmacist, Customer.");

        var user = await _userManager.FindByIdAsync(targetUserId);
        if (user == null)
            return null;

        if (targetUserId == currentAdminId && normalizedRole != "Admin")
            throw new InvalidOperationException("Administrators cannot remove their own Admin role.");

        if (!await _roleManager.RoleExistsAsync(normalizedRole))
            await _roleManager.CreateAsync(new IdentityRole(normalizedRole));

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
            await _userManager.RemoveFromRolesAsync(user, currentRoles);

        var addResult = await _userManager.AddToRoleAsync(user, normalizedRole);
        if (!addResult.Succeeded)
            throw new InvalidOperationException(string.Join(", ", addResult.Errors.Select(e => e.Description)));

        return new UserResponseDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Role = normalizedRole,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }
}
