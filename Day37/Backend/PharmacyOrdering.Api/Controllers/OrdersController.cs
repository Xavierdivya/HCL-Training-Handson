using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyOrdering.Api.DTOs.Orders;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Customer")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet("addresses")]
    public async Task<IActionResult> GetAddresses()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        return Ok(await _orderService.GetAddressesAsync(userId));
    }

    [HttpPost("addresses")]
    public async Task<IActionResult> AddAddress([FromBody] CreateDeliveryAddressRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var created = await _orderService.AddAddressAsync(userId, request);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpDelete("addresses/{addressId:int}")]
    public async Task<IActionResult> DeleteAddress(int addressId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var deleted = await _orderService.DeleteAddressAsync(addressId, userId);
        if (!deleted)
            return NotFound();

        return NoContent();
    }

    [HttpPost]
    public async Task<IActionResult> PlaceOrder([FromBody] CreateOrderRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var created = await _orderService.PlaceOrderAsync(userId, request);
        return CreatedAtAction(nameof(GetMyOrderById), new { id = created.OrderId }, created);
    }

    [HttpPost("{id:int}/attach-prescription")]
    public async Task<IActionResult> AttachPrescription(int id, [FromBody] AttachPrescriptionRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var updated = await _orderService.AttachPrescriptionAsync(id, userId, request.PrescriptionId);
        if (updated == null)
            return NotFound(new { message = "Order not found." });

        return Ok(updated);
    }

    [HttpGet("my-orders")]
    public async Task<IActionResult> GetMyOrders()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        return Ok(await _orderService.GetMyOrdersAsync(userId));
    }

    [HttpGet("my-orders/{id:int}")]
    public async Task<IActionResult> GetMyOrderById(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var order = await _orderService.GetMyOrderByIdAsync(id, userId);
        if (order == null)
            return NotFound(new { message = "Order not found." });

        return Ok(order);
    }

    [HttpPut("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var cancelled = await _orderService.CancelMyOrderAsync(id, userId);
        if (!cancelled)
            return NotFound(new { message = "Order not found." });

        return NoContent();
    }
}
