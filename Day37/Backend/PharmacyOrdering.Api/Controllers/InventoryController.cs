using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyOrdering.Api.DTOs.Inventory;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [HttpGet("batches")]
    public async Task<IActionResult> GetBatches([FromQuery] int? medicineId = null)
    {
        return Ok(await _inventoryService.GetBatchesAsync(medicineId));
    }

    [HttpPost("batches")]
    public async Task<IActionResult> AddBatch([FromBody] AddBatchRequestDto request)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(adminId))
            return Unauthorized();

        var created = await _inventoryService.AddBatchAsync(request, adminId);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("batches/{batchId:int}")]
    public async Task<IActionResult> UpdateBatchStock(int batchId, [FromBody] UpdateBatchStockRequestDto request)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(adminId))
            return Unauthorized();

        var updated = await _inventoryService.UpdateBatchStockAsync(batchId, request, adminId);
        if (updated == null)
            return NotFound(new { message = "Inventory batch not found." });

        return Ok(updated);
    }

    [HttpGet("alerts")]
    public async Task<IActionResult> GetAlerts()
    {
        return Ok(await _inventoryService.GetAlertsAsync());
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> GetTransactions([FromQuery] int? medicineId = null, [FromQuery] int take = 100)
    {
        return Ok(await _inventoryService.GetTransactionsAsync(medicineId, take));
    }
}
