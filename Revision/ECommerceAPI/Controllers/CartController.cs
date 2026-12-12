using System.Security.Claims;
using ECommerceAPI.Data;
using ECommerceAPI.DTO;
using ECommerceAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerceAPI.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize(Roles = "Customer")]
public sealed class CartController : ControllerBase
{
    private readonly ECommerceDbContext _db;
    public CartController(ECommerceDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<CartResponse>> Get(CancellationToken cancellationToken)
    {
        var customer = await FindCustomerAsync(cancellationToken);
        if (customer is null) return Conflict(new { message = "Customer profile is not available for this account." });
        return Ok(await ReadCartAsync(customer.CustomerId, cancellationToken));
    }

    [HttpPost("items")]
    public async Task<ActionResult<CartResponse>> Add(CartItemRequest request, CancellationToken cancellationToken)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.ProductId == request.ProductId && p.IsActive, cancellationToken);
        if (product is null) return NotFound(new { message = "Active product not found." });
        var customer = await FindCustomerAsync(cancellationToken);
        if (customer is null) return Conflict(new { message = "Customer profile is not available for this account." });
        var cart = await FindCartAsync(customer.CustomerId, cancellationToken);
        if (cart is null)
        {
            cart = new Cart { CustomerId = customer.CustomerId, CreatedAt = DateTime.UtcNow };
            _db.Carts.Add(cart);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var item = await _db.CartItems.FirstOrDefaultAsync(i => i.CartId == cart.CartId && i.ProductId == product.ProductId, cancellationToken);
        var newQuantity = (item?.Quantity ?? 0) + request.Quantity;
        if (newQuantity > product.StockQuantity)
            return Conflict(new { message = "Requested quantity exceeds available stock." });
        if (item is null)
            _db.CartItems.Add(new CartItem { CartId = cart.CartId, ProductId = product.ProductId, Quantity = request.Quantity });
        else
            item.Quantity = newQuantity;
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(await ReadCartAsync(customer.CustomerId, cancellationToken));
    }

    [HttpPut("items/{productId:int}")]
    public async Task<ActionResult<CartResponse>> Update(int productId, CartQuantityRequest request, CancellationToken cancellationToken)
    {
        var customer = await FindCustomerAsync(cancellationToken);
        if (customer is null) return Conflict(new { message = "Customer profile is not available for this account." });
        var cart = await FindCartAsync(customer.CustomerId, cancellationToken);
        var item = cart is null ? null : await _db.CartItems.Include(i => i.Product)
            .FirstOrDefaultAsync(i => i.CartId == cart.CartId && i.ProductId == productId, cancellationToken);
        if (item is null || item.Product is null || !item.Product.IsActive)
            return NotFound(new { message = "Cart item not found." });
        if (request.Quantity > item.Product.StockQuantity)
            return Conflict(new { message = "Requested quantity exceeds available stock." });
        item.Quantity = request.Quantity;
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(await ReadCartAsync(customer.CustomerId, cancellationToken));
    }

    [HttpDelete("items/{productId:int}")]
    public async Task<ActionResult<CartResponse>> Remove(int productId, CancellationToken cancellationToken)
    {
        var customer = await FindCustomerAsync(cancellationToken);
        if (customer is null) return Conflict(new { message = "Customer profile is not available for this account." });
        var cart = await FindCartAsync(customer.CustomerId, cancellationToken);
        if (cart is null) return Ok(new CartResponse());
        var item = await _db.CartItems.FirstOrDefaultAsync(i => i.CartId == cart.CartId && i.ProductId == productId, cancellationToken);
        if (item is null) return NotFound(new { message = "Cart item not found." });
        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(await ReadCartAsync(customer.CustomerId, cancellationToken));
    }

    private string? Email => User.FindFirstValue(ClaimTypes.Email)?.Trim().ToLowerInvariant();

    private Task<Customer?> FindCustomerAsync(CancellationToken ct) =>
        Email is { Length: > 0 } email
            ? _db.Customers.FirstOrDefaultAsync(c => c.Email.ToLower() == email, ct)
            : Task.FromResult<Customer?>(null);

    private Task<Cart?> FindCartAsync(int customerId, CancellationToken ct) =>
        _db.Carts.OrderBy(c => c.CartId).FirstOrDefaultAsync(c => c.CustomerId == customerId, ct);

    private async Task<CartResponse> ReadCartAsync(int customerId, CancellationToken ct)
    {
        var cart = await FindCartAsync(customerId, ct);
        if (cart is null) return new CartResponse();
        var items = await _db.CartItems.AsNoTracking()
            .Where(i => i.CartId == cart.CartId && i.Product != null && i.Product.IsActive)
            .Select(i => new CartLineResponse
            {
                ProductId = i.ProductId, ProductName = i.Product!.ProductName,
                UnitPrice = i.Product.Price, StockQuantity = i.Product.StockQuantity,
                Quantity = i.Quantity
            }).ToListAsync(ct);
        return new CartResponse { Items = items, Total = items.Sum(i => i.LineTotal) };
    }
}
