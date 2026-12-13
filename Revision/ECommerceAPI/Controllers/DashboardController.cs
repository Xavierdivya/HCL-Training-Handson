using ECommerceAPI.DTO;
using ECommerceAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceAPI.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "Admin")]
public sealed class DashboardController : ControllerBase
{
    private readonly IInventoryService _inventory;
    public DashboardController(IInventoryService inventory) => _inventory = inventory;

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryResponse>> Summary([FromQuery] int lowStockThreshold = 5, CancellationToken cancellationToken = default)
    {
        if (lowStockThreshold < 0 || lowStockThreshold > 1_000_000)
            return BadRequest(new { message = "Low stock threshold must be between 0 and 1,000,000." });
        return Ok(await _inventory.GetDashboardSummaryAsync(lowStockThreshold, cancellationToken));
    }

    [HttpGet("sales-by-category")]
    public async Task<ActionResult<IReadOnlyList<CategorySalesResponse>>> SalesByCategory(CancellationToken cancellationToken) =>
        Ok(await _inventory.GetSalesByCategoryAsync(cancellationToken));
}
