using System.ComponentModel.DataAnnotations;
using PharmacyOrdering.Api.Enums;

namespace PharmacyOrdering.Api.DTOs.Prescriptions;

public class PrescriptionResponseDto
{
    public int PrescriptionId { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? PatientNotes { get; set; }
    public string? PharmacistNotes { get; set; }
    public string? RejectionReason { get; set; }
    public string? ReviewedByName { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime UploadedAt { get; set; }
    public List<PrescriptionOrderSummaryDto> AssociatedOrders { get; set; } = new();
}

public class PrescriptionOrderSummaryDto
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string OrderStatus { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public List<PrescriptionOrderItemSummaryDto> Items { get; set; } = new();
}

public class PrescriptionOrderItemSummaryDto
{
    public int MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public bool IsPrescriptionRequired { get; set; }
}

public class ReviewPrescriptionRequestDto
{
    [Required]
    public PrescriptionStatus Status { get; set; }

    [MaxLength(1000)]
    public string? PharmacistNotes { get; set; }

    [MaxLength(500)]
    public string? RejectionReason { get; set; }
}
