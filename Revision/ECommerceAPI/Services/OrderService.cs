using System.Data;
using ECommerceAPI.Data;
using ECommerceAPI.DTO;
using ECommerceAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceAPI.Services;

public sealed class OrderService : IOrderService
{
    private readonly ECommerceDbContext _db;
    private readonly IPaymentSimulator _payments;
    private readonly ILogger<OrderService> _logger;

    public OrderService(ECommerceDbContext db, IPaymentSimulator payments, ILogger<OrderService> logger)
    {
        _db = db;
        _payments = payments;
        _logger = logger;
    }

    public async Task<OrderOperationResult> CheckoutAsync(string email, CheckoutRequest request, CancellationToken ct)
    {
        var customer = await FindCustomerAsync(email, ct);
        if (customer is null) return new(404, "Customer profile was not found.");

        var cart = await _db.Carts.Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.CustomerId == customer.CustomerId, ct);
        if (cart is null || cart.Items.Count == 0) return new(400, "Your cart is empty.");
        if (cart.Items.Any(i => i.Product is null || !i.Product.IsActive))
            return new(409, "A product in your cart is no longer available.");

        var products = cart.Items.Select(i => i.Product!).ToDictionary(p => p.ProductId);
        if (cart.Items.Any(i => i.Quantity < 1 || products[i.ProductId].StockQuantity < i.Quantity))
            return new(409, "One or more cart quantities exceed current stock.");

        var total = cart.Items.Sum(i => products[i.ProductId].Price * i.Quantity);
        if (total <= 0) return new(400, "The order total must be greater than zero.");

        await using var transaction = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
            : null;

        var originalStock = products.ToDictionary(pair => pair.Key, pair => pair.Value.StockQuantity);
        var address = new Address
        {
            CustomerId = customer.CustomerId,
            Street = request.Street.Trim(), City = request.City.Trim(),
            State = request.State.Trim(), PostalCode = request.PostalCode.Trim()
        };
        var order = new Order
        {
            CustomerId = customer.CustomerId,
            Address = address,
            OrderDate = DateTime.UtcNow,
            OrderStatus = "Pending",
            Items = cart.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                Product = products[i.ProductId],
                Quantity = i.Quantity,
                UnitPrice = products[i.ProductId].Price
            }).ToList()
        };
        var payment = new Payment
        {
            Order = order, Amount = total, PaymentMethod = request.PaymentMethod,
            PaymentStatus = "Pending", PaymentDate = DateTime.UtcNow
        };
        order.Payment = payment;

        try
        {
            if (_db.Database.IsRelational())
            {
                foreach (var item in cart.Items)
                {
                    var affected = await _db.Products
                        .Where(p => p.ProductId == item.ProductId && p.IsActive && p.StockQuantity >= item.Quantity)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.StockQuantity, p => p.StockQuantity - item.Quantity), ct);
                    if (affected != 1)
                    {
                        await transaction!.RollbackAsync(ct);
                        return new(409, "Product stock changed during checkout. Please review your cart.");
                    }
                }
            }
            else
            {
                foreach (var item in cart.Items)
                    products[item.ProductId].StockQuantity -= item.Quantity;
            }

            _db.Orders.Add(order);
            _db.Payments.Add(payment);
            await _db.SaveChangesAsync(ct);

            bool paid;
            try
            {
                paid = await _payments.ProcessAsync(total, request.PaymentMethod, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Simulated payment processor failed for order {OrderId}.", order.OrderId);
                paid = false;
            }

            if (!paid)
            {
                if (transaction is not null)
                    await transaction.RollbackAsync(ct);
                else
                    await CompensateInMemoryCheckoutAsync(order, address, originalStock, ct);
                return new(402, "Payment failed. No order was placed and your cart was kept.");
            }

            payment.PaymentStatus = "Success";
            _db.CartItems.RemoveRange(cart.Items);
            await _db.SaveChangesAsync(ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            return new(201, "Order placed successfully.", Map(order));
        }
        catch
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<IReadOnlyList<OrderResponse>> GetOrdersAsync(string email, bool isAdmin, CancellationToken ct)
    {
        var query = OrderQuery();
        if (!isAdmin)
        {
            var customer = await FindCustomerAsync(email, ct);
            if (customer is null) return Array.Empty<OrderResponse>();
            query = query.Where(o => o.CustomerId == customer.CustomerId);
        }
        var orders = await query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.OrderId).ToListAsync(ct);
        return orders.Select(Map).ToList();
    }

    public async Task<OrderResponse?> GetOrderAsync(int orderId, string email, bool isAdmin, CancellationToken ct)
    {
        var query = OrderQuery().Where(o => o.OrderId == orderId);
        if (!isAdmin)
        {
            var customer = await FindCustomerAsync(email, ct);
            if (customer is null) return null;
            query = query.Where(o => o.CustomerId == customer.CustomerId);
        }
        var order = await query.FirstOrDefaultAsync(ct);
        return order is null ? null : Map(order);
    }

    public async Task<OrderOperationResult> CancelAsync(int orderId, string email, bool isAdmin, CancellationToken ct)
    {
        var query = _db.Orders.Include(o => o.Items).ThenInclude(i => i.Product).Include(o => o.Payment)
            .Where(o => o.OrderId == orderId);
        if (!isAdmin)
        {
            var customer = await FindCustomerAsync(email, ct);
            if (customer is null) return new(404, "Order not found.");
            query = query.Where(o => o.CustomerId == customer.CustomerId);
        }

        var order = await query.FirstOrDefaultAsync(ct);
        if (order is null) return new(404, "Order not found.");
        if (order.OrderStatus != "Pending" && (!isAdmin || order.OrderStatus != "Confirmed"))
            return new(409, "Only pending customer orders, or pending/confirmed admin orders, can be cancelled.");

        await using var transaction = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
            : null;
        try
        {
            foreach (var item in order.Items)
            {
                if (item.Product is null) continue;
                if (_db.Database.IsRelational())
                {
                    await _db.Products.Where(p => p.ProductId == item.ProductId)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.StockQuantity, p => p.StockQuantity + item.Quantity), ct);
                }
                else
                {
                    item.Product.StockQuantity += item.Quantity;
                }
            }
            order.OrderStatus = "Cancelled";
            if (order.Payment is not null) order.Payment.PaymentStatus = "Refunded";
            await _db.SaveChangesAsync(ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            return new(200, "Order cancelled.", Map(order));
        }
        catch
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<OrderOperationResult> UpdateStatusAsync(int orderId, string status, CancellationToken ct)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId, ct);
        if (order is null) return new(404, "Order not found.");
        var validNext = (order.OrderStatus, status) switch
        {
            ("Pending", "Confirmed") => true,
            ("Confirmed", "Shipped") => true,
            ("Shipped", "Delivered") => true,
            _ => false
        };
        if (!validNext) return new(409, $"Order cannot transition from {order.OrderStatus} to {status}.");
        order.OrderStatus = status;
        await _db.SaveChangesAsync(ct);
        return new(200, "Order status updated.");
    }

    private Task<Customer?> FindCustomerAsync(string email, CancellationToken ct) =>
        _db.Customers.FirstOrDefaultAsync(c => c.Email.ToLower() == email.Trim().ToLower(), ct);

    private IQueryable<Order> OrderQuery() => _db.Orders.AsNoTracking()
        .Include(o => o.Address)
        .Include(o => o.Items).ThenInclude(i => i.Product)
        .Include(o => o.Payment);

    private static OrderResponse Map(Order order)
    {
        var items = order.Items.Select(i => new OrderLineResponse(i.ProductId,
            i.Product?.ProductName ?? $"Product {i.ProductId}", i.Quantity, i.UnitPrice, i.UnitPrice * i.Quantity)).ToList();
        return new OrderResponse
        {
            OrderId = order.OrderId, OrderDate = order.OrderDate, Status = order.OrderStatus,
            Total = items.Sum(i => i.LineTotal),
            Address = order.Address is null ? null : new(order.Address.Street, order.Address.City, order.Address.State, order.Address.PostalCode),
            Items = items,
            Payment = order.Payment is null ? null : new(order.Payment.PaymentMethod, order.Payment.PaymentStatus, order.Payment.Amount)
        };
    }

    private async Task CompensateInMemoryCheckoutAsync(Order order, Address address, Dictionary<int, int> originalStock, CancellationToken ct)
    {
        foreach (var (productId, quantity) in originalStock)
        {
            var product = await _db.Products.FirstOrDefaultAsync(p => p.ProductId == productId, ct);
            if (product is not null) product.StockQuantity = quantity;
        }
        if (order.Payment is not null) _db.Payments.Remove(order.Payment);
        _db.OrderItems.RemoveRange(order.Items);
        _db.Orders.Remove(order);
        _db.Addresses.Remove(address);
        await _db.SaveChangesAsync(ct);
    }
}
