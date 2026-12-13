using System.Security.Claims;
using ECommerceAPI.DTO;
using ECommerceAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceAPI.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize(Roles = "Admin")]
public sealed class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventory;
    public InventoryController(IInventoryService inventory) => _inventory = inventory;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InventoryItemResponse>>> GetInventory(CancellationToken cancellationToken) =>
        Ok(await _inventory.GetInventoryAsync(cancellationToken));

    [HttpGet("{productId:int}/history")]
    public async Task<ActionResult<IReadOnlyList<InventoryAdjustmentResponse>>> GetHistory(int productId, CancellationToken cancellationToken)
    {
        if (productId <= 0) return BadRequest(new { message = "Invalid product ID." });
        return Ok(await _inventory.GetHistoryAsync(productId, cancellationToken));
    }

    [HttpPost("{productId:int}/adjustments")]
    public async Task<IActionResult> Adjust(int productId, StockAdjustmentRequest request, CancellationToken cancellationToken)
    {
        if (productId <= 0) return BadRequest(new { message = "Invalid product ID." });
        var admin = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await _inventory.AdjustAsync(productId, request.QuantityChange, request.Reason, admin ?? string.Empty, cancellationToken);
        if (result.StatusCode != 200) return StatusCode(result.StatusCode, new { message = result.Message });
        return Ok(new { message = result.Message, inventory = result.Inventory });
    }
}
