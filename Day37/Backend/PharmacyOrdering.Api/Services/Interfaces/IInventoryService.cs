using PharmacyOrdering.Api.DTOs.Inventory;
using PharmacyOrdering.Api.Models;

namespace PharmacyOrdering.Api.Services.Interfaces;

public interface IInventoryService
{
    Task<List<MedicineBatchResponseDto>> GetBatchesAsync(int? medicineId = null);
    Task<MedicineBatchResponseDto> AddBatchAsync(AddBatchRequestDto request, string performedByUserId);
    Task<MedicineBatchResponseDto?> UpdateBatchStockAsync(int batchId, UpdateBatchStockRequestDto request, string performedByUserId);
    Task<InventoryAlertsResponseDto> GetAlertsAsync();
    Task<List<InventoryTransactionResponseDto>> GetTransactionsAsync(int? medicineId = null, int take = 100);
    Task DeductStockForOrderAsync(Order order, string? performedByUserId);
    Task RestoreStockForOrderAsync(Order order, string? performedByUserId);
}
