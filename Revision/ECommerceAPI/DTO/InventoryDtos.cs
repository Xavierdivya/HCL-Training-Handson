using System.ComponentModel.DataAnnotations;

namespace ECommerceAPI.DTO;

public sealed class StockAdjustmentRequest : IValidatableObject
{
    [Required]
    public int QuantityChange { get; init; }

    [Required, StringLength(250, MinimumLength = 3)]
    public string Reason { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (QuantityChange == 0 || Math.Abs((long)QuantityChange) > 1_000_000)
            yield return new ValidationResult("QuantityChange must be between -1,000,000 and 1,000,000, excluding zero.", [nameof(QuantityChange)]);
        if (string.IsNullOrWhiteSpace(Reason))
            yield return new ValidationResult("A reason is required.", [nameof(Reason)]);
    }
}

public sealed record InventoryItemResponse(
    int ProductId,
    string ProductName,
    string CategoryName,
    int AvailableQuantity,
    bool IsActive);

public sealed record InventoryAdjustmentResponse(
    int InventoryId,
    int ProductId,
    string ProductName,
    int QuantityChange,
    int QuantityAfter,
    string Reason,
    string AdjustedBy,
    DateTime AdjustedAt);

public sealed record InventoryOperationResult(int StatusCode, string Message, InventoryItemResponse? Inventory = null);

public sealed record DashboardSummaryResponse(
    int TotalProducts,
    int TotalCustomers,
    int TotalOrders,
    int PendingOrders,
    long TotalInventoryUnits,
    int LowStockProducts,
    int OutOfStockProducts,
    decimal SuccessfulPaymentRevenue);

public sealed record CategorySalesResponse(
    int CategoryId,
    string CategoryName,
    int UnitsSold,
    decimal Revenue);
