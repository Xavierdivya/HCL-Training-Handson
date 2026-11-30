using PharmacyOrdering.Api.DTOs.Inventory;
using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Services.Implementations;

public class InventoryService : IInventoryService
{
    private const int NearExpiryDays = 60;

    private readonly IInventoryRepository _inventoryRepository;
    private readonly IMedicineRepository _medicineRepository;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(
        IInventoryRepository inventoryRepository,
        IMedicineRepository medicineRepository,
        ILogger<InventoryService> logger)
    {
        _inventoryRepository = inventoryRepository;
        _medicineRepository = medicineRepository;
        _logger = logger;
    }

    public async Task<List<MedicineBatchResponseDto>> GetBatchesAsync(int? medicineId = null)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var nearCutoff = today.AddDays(NearExpiryDays);
        var batches = await _inventoryRepository.GetBatchesAsync(medicineId);

        return batches.Select(b => MapBatch(b, today, nearCutoff)).ToList();
    }

    public async Task<MedicineBatchResponseDto> AddBatchAsync(AddBatchRequestDto request, string performedByUserId)
    {
        var medicine = await _medicineRepository.GetByIdAsync(request.MedicineId, includeInactive: true);
        if (medicine == null)
            throw new KeyNotFoundException("Medicine not found.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.ExpiryDate <= today)
            throw new ArgumentException("Cannot add an already expired batch to sellable inventory.");

        var batchNumber = request.BatchNumber.Trim().ToUpperInvariant();
        if (await _inventoryRepository.BatchNumberExistsAsync(request.MedicineId, batchNumber))
            throw new InvalidOperationException($"Batch number '{batchNumber}' already exists for this medicine.");

        var batch = new MedicineBatch
        {
            MedicineId = request.MedicineId,
            BatchNumber = batchNumber,
            ExpiryDate = request.ExpiryDate,
            InitialQuantity = request.Quantity,
            AvailableQuantity = request.Quantity,
            ReceivedDate = DateTime.UtcNow,
            IsActive = true
        };

        await _inventoryRepository.AddBatchAsync(batch);
        await _inventoryRepository.SaveChangesAsync();

        await _inventoryRepository.AddTransactionAsync(new InventoryTransaction
        {
            MedicineId = batch.MedicineId,
            BatchId = batch.BatchId,
            TransactionType = InventoryTransactionType.StockAdded,
            QuantityChange = request.Quantity,
            PerformedByUserId = performedByUserId,
            Notes = $"Batch {batch.BatchNumber} received (Expiry {batch.ExpiryDate})",
            CreatedAt = DateTime.UtcNow
        });
        await _inventoryRepository.SaveChangesAsync();

        var saved = await _inventoryRepository.GetBatchByIdAsync(batch.BatchId) ?? batch;
        return MapBatch(saved, today, today.AddDays(NearExpiryDays));
    }

    public async Task<MedicineBatchResponseDto?> UpdateBatchStockAsync(
        int batchId,
        UpdateBatchStockRequestDto request,
        string performedByUserId)
    {
        var batch = await _inventoryRepository.GetBatchByIdAsync(batchId);
        if (batch == null)
            return null;

        var delta = request.AvailableQuantity - batch.AvailableQuantity;
        batch.AvailableQuantity = request.AvailableQuantity;
        batch.IsActive = request.IsActive;

        if (delta != 0)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var txType = batch.ExpiryDate <= today && delta < 0
                ? InventoryTransactionType.ExpiredWriteOff
                : InventoryTransactionType.ManualAdjustment;

            await _inventoryRepository.AddTransactionAsync(new InventoryTransaction
            {
                MedicineId = batch.MedicineId,
                BatchId = batch.BatchId,
                TransactionType = txType,
                QuantityChange = delta,
                PerformedByUserId = performedByUserId,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? "Admin batch stock update" : request.Notes.Trim(),
                CreatedAt = DateTime.UtcNow
            });
        }

        await _inventoryRepository.SaveChangesAsync();
        var todayCheck = DateOnly.FromDateTime(DateTime.UtcNow);
        return MapBatch(batch, todayCheck, todayCheck.AddDays(NearExpiryDays));
    }

    public async Task<InventoryAlertsResponseDto> GetAlertsAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var nearCutoff = today.AddDays(NearExpiryDays);

        var medicines = await _inventoryRepository.GetActiveMedicinesWithBatchesAsync();
        var lowStock = medicines
            .Select(m => new
            {
                Medicine = m,
                Available = m.Batches
                    .Where(b => b.IsActive && b.AvailableQuantity > 0 && b.ExpiryDate > today)
                    .Sum(b => b.AvailableQuantity)
            })
            .Where(x => x.Available <= x.Medicine.LowStockThreshold)
            .Select(x => new LowStockMedicineDto
            {
                MedicineId = x.Medicine.MedicineId,
                Name = x.Medicine.Name,
                SKU = x.Medicine.SKU,
                AvailableStock = x.Available,
                LowStockThreshold = x.Medicine.LowStockThreshold
            })
            .OrderBy(x => x.AvailableStock)
            .ToList();

        var expiryBatches = await _inventoryRepository.GetExpiredOrNearExpiryBatchesAsync(today, nearCutoff);

        return new InventoryAlertsResponseDto
        {
            LowStockMedicines = lowStock,
            ExpiredBatches = expiryBatches.Where(b => b.ExpiryDate <= today).Select(b => MapBatch(b, today, nearCutoff)).ToList(),
            NearExpiryBatches = expiryBatches.Where(b => b.ExpiryDate > today).Select(b => MapBatch(b, today, nearCutoff)).ToList()
        };
    }

    public async Task<List<InventoryTransactionResponseDto>> GetTransactionsAsync(int? medicineId = null, int take = 100)
    {
        var rows = await _inventoryRepository.GetTransactionsAsync(medicineId, take);
        return rows.Select(t => new InventoryTransactionResponseDto
        {
            TransactionId = t.TransactionId,
            MedicineId = t.MedicineId,
            MedicineName = t.Medicine?.Name ?? string.Empty,
            BatchId = t.BatchId,
            BatchNumber = t.Batch?.BatchNumber ?? string.Empty,
            OrderId = t.OrderId,
            TransactionType = t.TransactionType.ToString(),
            QuantityChange = t.QuantityChange,
            PerformedByName = t.PerformedByUser?.FullName,
            Notes = t.Notes,
            CreatedAt = t.CreatedAt
        }).ToList();
    }

    public async Task DeductStockForOrderAsync(Order order, string? performedByUserId)
    {
        if (order.InventoryDeducted)
        {
            _logger.LogWarning("Skipped duplicate inventory deduction for Order {OrderNumber}", order.OrderNumber);
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        foreach (var item in order.Items)
        {
            var batches = await _inventoryRepository.GetSellableBatchesForMedicineAsync(item.MedicineId, today);
            var totalAvailable = batches.Sum(b => b.AvailableQuantity);

            if (totalAvailable < item.Quantity)
            {
                var medName = item.Medicine?.Name ?? $"Medicine #{item.MedicineId}";
                throw new InvalidOperationException(
                    $"Insufficient non-expired stock for '{medName}'. Available: {totalAvailable}, requested: {item.Quantity}.");
            }

            var remainingToDeduct = item.Quantity;
            foreach (var batch in batches)
            {
                if (remainingToDeduct <= 0)
                    break;

                var take = Math.Min(batch.AvailableQuantity, remainingToDeduct);
                batch.AvailableQuantity -= take;
                remainingToDeduct -= take;

                await _inventoryRepository.AddTransactionAsync(new InventoryTransaction
                {
                    MedicineId = item.MedicineId,
                    BatchId = batch.BatchId,
                    OrderId = order.OrderId,
                    TransactionType = InventoryTransactionType.OrderDeducted,
                    QuantityChange = -take,
                    PerformedByUserId = performedByUserId,
                    Notes = $"Order {order.OrderNumber} deduction",
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        order.InventoryDeducted = true;
        await _inventoryRepository.SaveChangesAsync();
    }

    public async Task RestoreStockForOrderAsync(Order order, string? performedByUserId)
    {
        if (!order.InventoryDeducted)
            return;

        var transactions = await _inventoryRepository.GetTransactionsAsync(null, 500);
        var orderDeductions = transactions
            .Where(t => t.OrderId == order.OrderId && t.TransactionType == InventoryTransactionType.OrderDeducted)
            .ToList();

        foreach (var deduction in orderDeductions)
        {
            var batch = await _inventoryRepository.GetBatchByIdAsync(deduction.BatchId);
            if (batch == null)
                continue;

            var qtyToRestore = Math.Abs(deduction.QuantityChange);
            batch.AvailableQuantity += qtyToRestore;

            await _inventoryRepository.AddTransactionAsync(new InventoryTransaction
            {
                MedicineId = deduction.MedicineId,
                BatchId = batch.BatchId,
                OrderId = order.OrderId,
                TransactionType = InventoryTransactionType.OrderCancelledRestored,
                QuantityChange = qtyToRestore,
                PerformedByUserId = performedByUserId,
                Notes = $"Restored from cancelled/rejected Order {order.OrderNumber}",
                CreatedAt = DateTime.UtcNow
            });
        }

        order.InventoryDeducted = false;
        await _inventoryRepository.SaveChangesAsync();
    }

    private static MedicineBatchResponseDto MapBatch(MedicineBatch b, DateOnly today, DateOnly nearCutoff) => new()
    {
        BatchId = b.BatchId,
        MedicineId = b.MedicineId,
        MedicineName = b.Medicine?.Name ?? string.Empty,
        SKU = b.Medicine?.SKU ?? string.Empty,
        BatchNumber = b.BatchNumber,
        ExpiryDate = b.ExpiryDate,
        InitialQuantity = b.InitialQuantity,
        AvailableQuantity = b.AvailableQuantity,
        ReceivedDate = b.ReceivedDate,
        IsActive = b.IsActive,
        IsExpired = b.ExpiryDate <= today,
        IsNearExpiry = b.ExpiryDate > today && b.ExpiryDate <= nearCutoff
    };
}
