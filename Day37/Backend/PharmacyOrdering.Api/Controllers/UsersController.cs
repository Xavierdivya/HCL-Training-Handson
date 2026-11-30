using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyOrdering.Api.DTOs.Users;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers([FromQuery] string? role = null)
    {
        return Ok(await _userService.GetUsersAsync(role));
    }

    [HttpPost("pharmacists")]
    public async Task<IActionResult> CreatePharmacist([FromBody] CreatePharmacistRequestDto request)
    {
        var created = await _userService.CreatePharmacistAsync(request);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{userId}/status")]
    public async Task<IActionResult> UpdateStatus(string userId, [FromBody] UpdateUserStatusRequestDto request)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(adminId))
            return Unauthorized();

        var updated = await _userService.UpdateUserStatusAsync(userId, adminId, request.IsActive);
        if (updated == null)
            return NotFound(new { message = "User not found." });

        return Ok(updated);
    }

    [HttpPut("{userId}/role")]
    public async Task<IActionResult> AssignRole(string userId, [FromBody] AssignRoleRequestDto request)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(adminId))
            return Unauthorized();

        var updated = await _userService.AssignRoleAsync(userId, adminId, request.Role);
        if (updated == null)
            return NotFound(new { message = "User not found." });

        return Ok(updated);
    }
}
