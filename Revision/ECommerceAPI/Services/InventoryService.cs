using System.Data;
using ECommerceAPI.Data;
using ECommerceAPI.DTO;
using ECommerceAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceAPI.Services;

public sealed class InventoryService : IInventoryService
{
    private readonly ECommerceDbContext _db;

    public InventoryService(ECommerceDbContext db) => _db = db;

    public async Task<IReadOnlyList<InventoryItemResponse>> GetInventoryAsync(CancellationToken cancellationToken) =>
        await _db.Products.AsNoTracking()
            .OrderBy(p => p.ProductName)
            .Select(p => new InventoryItemResponse(p.ProductId, p.ProductName,
                p.Category == null ? string.Empty : p.Category.CategoryName, p.StockQuantity, p.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InventoryAdjustmentResponse>> GetHistoryAsync(int productId, CancellationToken cancellationToken) =>
        await _db.InventoryAdjustments.AsNoTracking()
            .Where(i => i.ProductId == productId)
            .OrderByDescending(i => i.AdjustedAt).ThenByDescending(i => i.InventoryId)
            .Select(i => new InventoryAdjustmentResponse(i.InventoryId, i.ProductId,
                i.Product == null ? $"Product {i.ProductId}" : i.Product.ProductName,
                i.QuantityChange, i.QuantityAfter, i.Reason, i.AdjustedBy, i.AdjustedAt))
            .ToListAsync(cancellationToken);

    public async Task<InventoryOperationResult> AdjustAsync(int productId, int quantityChange, string reason, string adjustedBy, CancellationToken cancellationToken)
    {
        if (productId <= 0 || quantityChange == 0 || Math.Abs((long)quantityChange) > 1_000_000 ||
            string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 250 || string.IsNullOrWhiteSpace(adjustedBy))
            return new(400, "A valid product, non-zero adjustment, reason, and authenticated Admin are required.");

        if (!await _db.Products.AnyAsync(p => p.ProductId == productId, cancellationToken))
            return new(404, "Product not found.");

        await using var transaction = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken)
            : null;

        try
        {
            int stockAfter;
            if (_db.Database.IsRelational())
            {
                var canApply = _db.Products.Where(p => p.ProductId == productId &&
                    (quantityChange > 0
                        ? p.StockQuantity <= int.MaxValue - quantityChange
                        : p.StockQuantity >= -quantityChange));
                var changed = await canApply.ExecuteUpdateAsync(setters =>
                    setters.SetProperty(p => p.StockQuantity, p => p.StockQuantity + quantityChange), cancellationToken);
                if (changed != 1)
                {
                    await transaction!.RollbackAsync(cancellationToken);
                    return new(409, "The adjustment would produce an invalid stock quantity. Refresh inventory and try again.");
                }

                stockAfter = await _db.Products.AsNoTracking()
                    .Where(p => p.ProductId == productId).Select(p => p.StockQuantity)
                    .SingleAsync(cancellationToken);
            }
            else
            {
                var product = await _db.Products.SingleAsync(p => p.ProductId == productId, cancellationToken);
                var proposed = (long)product.StockQuantity + quantityChange;
                if (proposed < 0 || proposed > int.MaxValue)
                    return new(409, "The adjustment would produce an invalid stock quantity.");
                stockAfter = (int)proposed;
                product.StockQuantity = stockAfter;
            }

            _db.InventoryAdjustments.Add(new InventoryAdjustment
            {
                ProductId = productId,
                QuantityChange = quantityChange,
                QuantityAfter = stockAfter,
                Reason = reason.Trim(),
                AdjustedBy = adjustedBy.Trim(),
                AdjustedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);

            var result = await _db.Products.AsNoTracking()
                .Where(p => p.ProductId == productId)
                .Select(p => new InventoryItemResponse(p.ProductId, p.ProductName,
                    p.Category == null ? string.Empty : p.Category.CategoryName, p.StockQuantity, p.IsActive))
                .SingleAsync(cancellationToken);
            return new(200, "Inventory adjusted.", result);
        }
        catch
        {
            if (transaction is not null) await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<DashboardSummaryResponse> GetDashboardSummaryAsync(int lowStockThreshold, CancellationToken cancellationToken)
    {
        var products = _db.Products.AsNoTracking();
        var orders = _db.Orders.AsNoTracking();
        var stock = await products.GroupBy(_ => 1).Select(g => new
        {
            ProductCount = g.Count(),
            Units = g.Sum(p => (long)p.StockQuantity),
            Low = g.Count(p => p.StockQuantity <= lowStockThreshold),
            Empty = g.Count(p => p.StockQuantity == 0)
        }).SingleOrDefaultAsync(cancellationToken);
        var revenue = await _db.Payments.AsNoTracking().Where(p => p.PaymentStatus == "Success")
            .Select(p => (decimal?)p.Amount).SumAsync(cancellationToken) ?? 0m;

        return new DashboardSummaryResponse(
            stock?.ProductCount ?? 0,
            await _db.Customers.CountAsync(cancellationToken),
            await orders.CountAsync(cancellationToken),
            await orders.CountAsync(o => o.OrderStatus == "Pending", cancellationToken),
            stock?.Units ?? 0,
            stock?.Low ?? 0,
            stock?.Empty ?? 0,
            revenue);
    }

    public async Task<IReadOnlyList<CategorySalesResponse>> GetSalesByCategoryAsync(CancellationToken cancellationToken)
    {
        if (_db.Database.ProviderName?.Contains("InMemory", StringComparison.Ordinal) == true)
        {
            var lineItems = await _db.OrderItems.AsNoTracking()
                .Where(item => item.Order != null && item.Order.Payment != null &&
                    item.Order.Payment.PaymentStatus == "Success" && item.Product != null && item.Product.Category != null)
                .Select(item => new
                {
                    item.Product!.CategoryId,
                    CategoryName = item.Product.Category!.CategoryName,
                    item.Quantity,
                    item.UnitPrice
                }).ToListAsync(cancellationToken);

            return lineItems.GroupBy(item => new { item.CategoryId, item.CategoryName })
                .Select(group => new CategorySalesResponse(group.Key.CategoryId, group.Key.CategoryName,
                    group.Sum(item => item.Quantity), group.Sum(item => item.UnitPrice * item.Quantity)))
                .OrderByDescending(item => item.Revenue).ToList();
        }

        var successfulSales =
            from item in _db.OrderItems.AsNoTracking()
            join order in _db.Orders.AsNoTracking() on item.OrderId equals order.OrderId
            join payment in _db.Payments.AsNoTracking() on order.OrderId equals payment.OrderId
            join product in _db.Products.AsNoTracking() on item.ProductId equals product.ProductId
            join category in _db.Categories.AsNoTracking() on product.CategoryId equals category.CategoryId
            where payment.PaymentStatus == "Success"
            group item by new { category.CategoryId, category.CategoryName } into categoryGroup
            select new CategorySalesResponse(categoryGroup.Key.CategoryId, categoryGroup.Key.CategoryName,
                categoryGroup.Sum(item => item.Quantity), categoryGroup.Sum(item => item.UnitPrice * item.Quantity));

        return await successfulSales.OrderByDescending(item => item.Revenue).ToListAsync(cancellationToken);
    }
}
