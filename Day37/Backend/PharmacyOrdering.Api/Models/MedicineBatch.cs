using System.ComponentModel.DataAnnotations;

namespace PharmacyOrdering.Api.Models;

public class MedicineBatch
{
    [Key]
    public int BatchId { get; set; }

    public int MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;

    [Required]
    [MaxLength(80)]
    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public int InitialQuantity { get; set; }
    public int AvailableQuantity { get; set; }

    public DateTime ReceivedDate { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();
}
