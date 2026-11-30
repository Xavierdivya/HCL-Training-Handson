using Microsoft.EntityFrameworkCore;
using PharmacyOrdering.Api.Data;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;

namespace PharmacyOrdering.Api.Repositories.Implementations;

public class InventoryRepository : IInventoryRepository
{
    private readonly ApplicationDbContext _db;

    public InventoryRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<MedicineBatch>> GetBatchesAsync(int? medicineId = null)
    {
        var query = _db.MedicineBatches
            .Include(b => b.Medicine)
            .AsQueryable();

        if (medicineId.HasValue)
        {
            query = query.Where(b => b.MedicineId == medicineId.Value);
        }

        return await query
            .OrderBy(b => b.ExpiryDate)
            .ThenBy(b => b.Medicine.Name)
            .ToListAsync();
    }

    public async Task<MedicineBatch?> GetBatchByIdAsync(int batchId)
    {
        return await _db.MedicineBatches
            .Include(b => b.Medicine)
            .FirstOrDefaultAsync(b => b.BatchId == batchId);
    }

    public async Task<bool> BatchNumberExistsAsync(int medicineId, string batchNumber)
    {
        var normalized = batchNumber.Trim().ToLower();
        return await _db.MedicineBatches.AnyAsync(b =>
            b.MedicineId == medicineId && b.BatchNumber.ToLower() == normalized);
    }

    public async Task<List<MedicineBatch>> GetSellableBatchesForMedicineAsync(int medicineId, DateOnly today)
    {
        return await _db.MedicineBatches
            .Where(b => b.MedicineId == medicineId && b.IsActive && b.AvailableQuantity > 0 && b.ExpiryDate > today)
            .OrderBy(b => b.ExpiryDate)
            .ThenBy(b => b.BatchId)
            .ToListAsync();
    }

    public async Task<List<MedicineBatch>> GetExpiredOrNearExpiryBatchesAsync(DateOnly today, DateOnly nearExpiryCutoff)
    {
        return await _db.MedicineBatches
            .Include(b => b.Medicine)
            .Where(b => b.IsActive && b.AvailableQuantity > 0 && b.ExpiryDate <= nearExpiryCutoff)
            .OrderBy(b => b.ExpiryDate)
            .ToListAsync();
    }

    public async Task<List<Medicine>> GetActiveMedicinesWithBatchesAsync()
    {
        return await _db.Medicines
            .Include(m => m.Batches)
            .Where(m => m.IsActive)
            .OrderBy(m => m.Name)
            .ToListAsync();
    }

    public async Task<List<InventoryTransaction>> GetTransactionsAsync(int? medicineId = null, int take = 100)
    {
        var query = _db.InventoryTransactions
            .Include(t => t.Medicine)
            .Include(t => t.Batch)
            .Include(t => t.PerformedByUser)
            .AsQueryable();

        if (medicineId.HasValue)
        {
            query = query.Where(t => t.MedicineId == medicineId.Value);
        }

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .Take(Math.Clamp(take, 1, 500))
            .ToListAsync();
    }

    public async Task AddBatchAsync(MedicineBatch batch)
    {
        await _db.MedicineBatches.AddAsync(batch);
    }

    public async Task AddTransactionAsync(InventoryTransaction transaction)
    {
        await _db.InventoryTransactions.AddAsync(transaction);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }
}
