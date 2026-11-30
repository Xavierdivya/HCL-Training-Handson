using System.ComponentModel.DataAnnotations;
using PharmacyOrdering.Api.Enums;

namespace PharmacyOrdering.Api.Models;

public class Order
{
    [Key]
    public int OrderId { get; set; }

    [Required]
    [MaxLength(30)]
    public string OrderNumber { get; set; } = string.Empty;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int DeliveryAddressId { get; set; }
    public DeliveryAddress DeliveryAddress { get; set; } = null!;

    [Required]
    [MaxLength(120)]
    public string DeliveryRecipient { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string DeliveryPhone { get; set; } = string.Empty;

    [Required]
    [MaxLength(600)]
    public string DeliveryAddressSnapshot { get; set; } = string.Empty;

    public int? PrescriptionId { get; set; }
    public Prescription? Prescription { get; set; }

    public bool RequiresPrescription { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    public decimal TotalAmount { get; set; }

    public OrderStatus OrderStatus { get; set; } = OrderStatus.Pending;

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

    /// <summary>
    /// Guards against deducting inventory more than once for the same order.
    /// </summary>
    public bool InventoryDeducted { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
    public ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();
}
