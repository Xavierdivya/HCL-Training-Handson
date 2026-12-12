using System.Security.Claims;
using ECommerceAPI.DTO;
using ECommerceAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceAPI.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = "Customer,Admin")]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    public OrdersController(IOrderService orders) => _orders = orders;
    private string Email => User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
    private bool IsAdmin => User.IsInRole("Admin");

    [HttpPost("checkout")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Checkout(CheckoutRequest request, CancellationToken cancellationToken)
    {
        var result = await _orders.CheckoutAsync(Email, request, cancellationToken);
        if (result.Order is not null)
            return CreatedAtAction(nameof(GetById), new { id = result.Order.OrderId }, result.Order);
        return StatusCode(result.StatusCode, new { message = result.Message, paymentStatus = result.StatusCode == 402 ? "Failed" : null });
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _orders.GetOrdersAsync(Email, IsAdmin, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { message = "Invalid order ID." });
        var order = await _orders.GetOrderAsync(id, Email, IsAdmin, cancellationToken);
        return order is null ? NotFound(new { message = "Order not found." }) : Ok(order);
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { message = "Invalid order ID." });
        var result = await _orders.CancelAsync(id, Email, IsAdmin, cancellationToken);
        return result.Order is null
            ? StatusCode(result.StatusCode, new { message = result.Message })
            : Ok(result.Order);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatusRequest request, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { message = "Invalid order ID." });
        var result = await _orders.UpdateStatusAsync(id, request.Status, cancellationToken);
        return result.StatusCode == 200 ? Ok(new { message = result.Message }) : StatusCode(result.StatusCode, new { message = result.Message });
    }
}
