using System.ComponentModel.DataAnnotations;
using PharmacyOrdering.Api.Enums;

namespace PharmacyOrdering.Api.Models;

public class InventoryTransaction
{
    [Key]
    public int TransactionId { get; set; }

    public int MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;

    public int BatchId { get; set; }
    public MedicineBatch Batch { get; set; } = null!;

    public int? OrderId { get; set; }
    public Order? Order { get; set; }

    public InventoryTransactionType TransactionType { get; set; }

    public int QuantityChange { get; set; }

    public string? PerformedByUserId { get; set; }
    public ApplicationUser? PerformedByUser { get; set; }

    [MaxLength(300)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
