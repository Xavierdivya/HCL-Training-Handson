using System.ComponentModel.DataAnnotations;

namespace PharmacyOrdering.Api.DTOs.Inventory;

public class MedicineBatchResponseDto
{
    public int BatchId { get; set; }
    public int MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;
    public DateOnly ExpiryDate { get; set; }
    public int InitialQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public DateTime ReceivedDate { get; set; }
    public bool IsActive { get; set; }
    public bool IsExpired { get; set; }
    public bool IsNearExpiry { get; set; }
}

public class AddBatchRequestDto
{
    [Range(1, int.MaxValue)]
    public int MedicineId { get; set; }

    [Required]
    [MaxLength(80)]
    public string BatchNumber { get; set; } = string.Empty;

    [Required]
    public DateOnly ExpiryDate { get; set; }

    [Range(1, 1000000)]
    public int Quantity { get; set; }
}

public class UpdateBatchStockRequestDto
{
    [Range(0, 1000000)]
    public int AvailableQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    [MaxLength(300)]
    public string? Notes { get; set; }
}

public class InventoryTransactionResponseDto
{
    public int TransactionId { get; set; }
    public int MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public int BatchId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public int? OrderId { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public int QuantityChange { get; set; }
    public string? PerformedByName { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class LowStockMedicineDto
{
    public int MedicineId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public int AvailableStock { get; set; }
    public int LowStockThreshold { get; set; }
}

public class InventoryAlertsResponseDto
{
    public List<LowStockMedicineDto> LowStockMedicines { get; set; } = new();
    public List<MedicineBatchResponseDto> ExpiredBatches { get; set; } = new();
    public List<MedicineBatchResponseDto> NearExpiryBatches { get; set; } = new();
}
