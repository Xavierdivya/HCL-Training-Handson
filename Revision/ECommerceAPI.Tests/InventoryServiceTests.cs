using ECommerceAPI.Data;
using ECommerceAPI.Models;
using ECommerceAPI.Services;
using Microsoft.EntityFrameworkCore;

namespace ECommerceAPI.Tests;

public sealed class InventoryServiceTests
{
    private static (ECommerceDbContext Db, InventoryService Service) CreateService()
    {
        var db = new ECommerceDbContext(new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        return (db, new InventoryService(db));
    }

    [Fact]
    public async Task AdjustAsync_UpdatesProductAndRecordsAuditHistory()
    {
        var (db, service) = CreateService();
        db.Categories.Add(new Category { CategoryName = "Audio", IsActive = true });
        await db.SaveChangesAsync();
        db.Products.Add(new Product { ProductName = "Headphones", Price = 20, StockQuantity = 5, CategoryId = 1, IsActive = true });
        await db.SaveChangesAsync();

        var result = await service.AdjustAsync(1, 4, "Restock delivery", "admin@example.test", CancellationToken.None);

        Assert.Equal(200, result.StatusCode);
        Assert.Equal(9, result.Inventory!.AvailableQuantity);
        var adjustment = await db.InventoryAdjustments.SingleAsync();
        Assert.Equal(4, adjustment.QuantityChange);
        Assert.Equal(9, adjustment.QuantityAfter);
        Assert.Equal(9, (await db.Products.SingleAsync()).StockQuantity);
    }

    [Fact]
    public async Task AdjustAsync_RejectsInsufficientStockWithoutChangingStockOrHistory()
    {
        var (db, service) = CreateService();
        db.Products.Add(new Product { ProductName = "Headphones", Price = 20, StockQuantity = 2, CategoryId = 1, IsActive = true });
        await db.SaveChangesAsync();

        var result = await service.AdjustAsync(1, -3, "Damaged items", "admin@example.test", CancellationToken.None);

        Assert.Equal(409, result.StatusCode);
        Assert.Equal(2, (await db.Products.SingleAsync()).StockQuantity);
        Assert.Empty(await db.InventoryAdjustments.ToListAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1000001)]
    public async Task AdjustAsync_RejectsInvalidAdjustment(int quantityChange)
    {
        var (_, service) = CreateService();
        var result = await service.AdjustAsync(1, quantityChange, "Adjustment", "admin@example.test", CancellationToken.None);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task DashboardSummary_UsesStockAndPaymentAggregates()
    {
        var (db, service) = CreateService();
        var category = new Category { CategoryName = "Audio", IsActive = true };
        var customer = new Customer { FirstName = "Test", LastName = "Customer", Email = "customer@example.test", PasswordHash = "x" };
        db.AddRange(category, customer);
        await db.SaveChangesAsync();
        var product = new Product { ProductName = "Headphones", Price = 20, StockQuantity = 2, CategoryId = category.CategoryId, IsActive = true };
        var emptyProduct = new Product { ProductName = "Speaker", Price = 40, StockQuantity = 0, CategoryId = category.CategoryId, IsActive = true };
        db.AddRange(product, emptyProduct);
        await db.SaveChangesAsync();

        var address = new Address { CustomerId = customer.CustomerId, Street = "Main", City = "City", State = "State", PostalCode = "00000" };
        var order = new Order { CustomerId = customer.CustomerId, Address = address, OrderStatus = "Pending", Items = new List<OrderItem> { new() { ProductId = product.ProductId, Quantity = 2, UnitPrice = 20 } } };
        order.Payment = new Payment { Order = order, Amount = 40, PaymentMethod = "COD", PaymentStatus = "Success" };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var summary = await service.GetDashboardSummaryAsync(3, CancellationToken.None);
        var sales = await service.GetSalesByCategoryAsync(CancellationToken.None);

        Assert.Equal(2, summary.TotalProducts);
        Assert.Equal(1, summary.TotalCustomers);
        Assert.Equal(1, summary.TotalOrders);
        Assert.Equal(1, summary.PendingOrders);
        Assert.Equal(2, summary.TotalInventoryUnits);
        Assert.Equal(2, summary.LowStockProducts);
        Assert.Equal(1, summary.OutOfStockProducts);
        Assert.Equal(40m, summary.SuccessfulPaymentRevenue);
        var categorySales = Assert.Single(sales);
        Assert.Equal(2, categorySales.UnitsSold);
        Assert.Equal(40m, categorySales.Revenue);
    }
}
