using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyOrdering.Api.DTOs.Orders;
using PharmacyOrdering.Api.DTOs.Prescriptions;
using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Pharmacist")]
public class PharmacistController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IPrescriptionService _prescriptionService;
    private readonly IOrderService _orderService;

    public PharmacistController(
        IDashboardService dashboardService,
        IPrescriptionService prescriptionService,
        IOrderService orderService)
    {
        _dashboardService = dashboardService;
        _prescriptionService = prescriptionService;
        _orderService = orderService;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        return Ok(await _dashboardService.GetPharmacistStatsAsync());
    }

    [HttpGet("prescriptions")]
    public async Task<IActionResult> GetPrescriptions([FromQuery] PrescriptionStatus? status = null)
    {
        return Ok(await _prescriptionService.GetAllAsync(status));
    }

    [HttpPut("prescriptions/{id:int}/review")]
    public async Task<IActionResult> ReviewPrescription(int id, [FromBody] ReviewPrescriptionRequestDto request)
    {
        var pharmacistId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(pharmacistId))
            return Unauthorized();

        var reviewed = await _prescriptionService.ReviewAsync(id, pharmacistId, request);
        if (reviewed == null)
            return NotFound(new { message = "Prescription not found." });

        return Ok(reviewed);
    }

    [HttpGet("orders/awaiting-review")]
    public async Task<IActionResult> GetOrdersAwaitingReview()
    {
        return Ok(await _orderService.GetOrdersAwaitingReviewAsync());
    }

    [HttpPut("orders/{id:int}/status")]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusRequestDto request)
    {
        var pharmacistId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(pharmacistId))
            return Unauthorized();

        var updated = await _orderService.UpdateOrderStatusAsync(id, request.Status, pharmacistId, isPharmacistOnly: true);
        if (updated == null)
            return NotFound(new { message = "Order not found." });

        return Ok(updated);
    }
}
