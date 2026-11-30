using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyOrdering.Api.DTOs.Orders;
using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IOrderService _orderService;

    public AdminController(
        IDashboardService dashboardService,
        IOrderService orderService)
    {
        _dashboardService = dashboardService;
        _orderService = orderService;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        return Ok(await _dashboardService.GetAdminStatsAsync());
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetAllOrders([FromQuery] OrderStatus? status = null)
    {
        return Ok(await _orderService.GetAllOrdersAsync(status));
    }

    [HttpGet("orders/{id:int}")]
    public async Task<IActionResult> GetOrderById(int id)
    {
        var order = await _orderService.GetOrderByIdAsync(id);
        if (order == null)
            return NotFound(new { message = "Order not found." });

        return Ok(order);
    }

    [HttpPut("orders/{id:int}/status")]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusRequestDto request)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(adminId))
            return Unauthorized();

        var updated = await _orderService.UpdateOrderStatusAsync(id, request.Status, adminId, isPharmacistOnly: false);
        if (updated == null)
            return NotFound(new { message = "Order not found." });

        return Ok(updated);
    }
}
