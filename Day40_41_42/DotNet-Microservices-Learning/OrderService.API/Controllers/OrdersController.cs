
using Microsoft.AspNetCore.Mvc;
using OrderService.API.DTOs;
using OrderService.API.Services;

namespace OrderService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyCollection<OrderResponse>> GetAll()
    {
        return Ok(_orderService.GetAll());
    }

    [HttpGet("{id:int}")]
    public ActionResult<OrderResponse> GetById(int id)
    {
        var order = _orderService.GetById(id);

        return order is null ? NotFound() : Ok(order);
    }


    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create(CreateOrderRequest request)
    {
        try
        {
            var order = await _orderService.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetById),
                new { id = order.Id },
                order);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = ex.Message });
        }
    }



    [HttpPut("{id:int}/status")]
    public IActionResult UpdateStatus(
        int id,
        UpdateOrderStatusRequest request)
    {
        return _orderService.UpdateStatus(id, request)
            ? NoContent()
            : NotFound();
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        return _orderService.Delete(id)
            ? NoContent()
            : NotFound();
    }
}
