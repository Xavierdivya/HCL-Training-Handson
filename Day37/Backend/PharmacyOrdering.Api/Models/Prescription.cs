using System.ComponentModel.DataAnnotations;
using PharmacyOrdering.Api.Enums;

namespace PharmacyOrdering.Api.Models;

public class Prescription
{
    [Key]
    public int PrescriptionId { get; set; }

    [Required]
    [MaxLength(30)]
    public string ReferenceNumber { get; set; } = string.Empty;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [Required]
    [MaxLength(260)]
    public string StoredFileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(260)]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public PrescriptionStatus Status { get; set; } = PrescriptionStatus.Pending;

    [MaxLength(500)]
    public string? PatientNotes { get; set; }

    [MaxLength(1000)]
    public string? PharmacistNotes { get; set; }

    [MaxLength(500)]
    public string? RejectionReason { get; set; }

    public string? ReviewedByUserId { get; set; }
    public ApplicationUser? ReviewedByUser { get; set; }

    public DateTime? ReviewedAt { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
