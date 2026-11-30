using PharmacyOrdering.Api.Models;

namespace PharmacyOrdering.Api.Repositories.Interfaces;

public interface IInventoryRepository
{
    Task<List<MedicineBatch>> GetBatchesAsync(int? medicineId = null);
    Task<MedicineBatch?> GetBatchByIdAsync(int batchId);
    Task<bool> BatchNumberExistsAsync(int medicineId, string batchNumber);
    Task<List<MedicineBatch>> GetSellableBatchesForMedicineAsync(int medicineId, DateOnly today);
    Task<List<MedicineBatch>> GetExpiredOrNearExpiryBatchesAsync(DateOnly today, DateOnly nearExpiryCutoff);
    Task<List<Medicine>> GetActiveMedicinesWithBatchesAsync();
    Task<List<InventoryTransaction>> GetTransactionsAsync(int? medicineId = null, int take = 100);
    Task AddBatchAsync(MedicineBatch batch);
    Task AddTransactionAsync(InventoryTransaction transaction);
    Task SaveChangesAsync();
}
