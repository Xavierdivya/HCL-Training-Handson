using System.ComponentModel.DataAnnotations;
using PharmacyOrdering.Api.Enums;

namespace PharmacyOrdering.Api.Models;

public class Payment
{
    [Key]
    public int PaymentId { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

    public decimal Amount { get; set; }

    [MaxLength(100)]
    public string? TransactionReference { get; set; }

    [MaxLength(100)]
    public string ProviderName { get; set; } = string.Empty;

    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(300)]
    public string? FailureReason { get; set; }
}
