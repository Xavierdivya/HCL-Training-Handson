using System.ComponentModel.DataAnnotations;

namespace PharmacyOrdering.Api.Models;

public class Medicine
{
    [Key]
    public int MedicineId { get; set; }

    [Required]
    [MaxLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(160)]
    public string GenericName { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string BrandName { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public MedicineCategory Category { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public string SKU { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public bool IsPrescriptionRequired { get; set; }

    /// <summary>
    /// Medicines requiring additional legal authorization or special handling
    /// cannot be ordered through ordinary self-service checkout.
    /// </summary>
    public bool RequiresSpecialAuthorization { get; set; }

    public bool IsFeatured { get; set; }
    public bool IsPopular { get; set; }
    public bool IsActive { get; set; } = true;

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public int LowStockThreshold { get; set; } = 10;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<MedicineBatch> Batches { get; set; } = new List<MedicineBatch>();
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();
}
