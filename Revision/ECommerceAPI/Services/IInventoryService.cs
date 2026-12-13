using ECommerceAPI.DTO;

namespace ECommerceAPI.Services;

public interface IInventoryService
{
    Task<IReadOnlyList<InventoryItemResponse>> GetInventoryAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<InventoryAdjustmentResponse>> GetHistoryAsync(int productId, CancellationToken cancellationToken);
    Task<InventoryOperationResult> AdjustAsync(int productId, int quantityChange, string reason, string adjustedBy, CancellationToken cancellationToken);
    Task<DashboardSummaryResponse> GetDashboardSummaryAsync(int lowStockThreshold, CancellationToken cancellationToken);
    Task<IReadOnlyList<CategorySalesResponse>> GetSalesByCategoryAsync(CancellationToken cancellationToken);
}
