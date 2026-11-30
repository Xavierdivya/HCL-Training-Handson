using System.ComponentModel.DataAnnotations;
using PharmacyOrdering.Api.Enums;

namespace PharmacyOrdering.Api.DTOs.Orders;

public class DeliveryAddressDto
{
    public int DeliveryAddressId { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}

public class CreateDeliveryAddressRequestDto
{
    [Required]
    [MaxLength(120)]
    public string RecipientName { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string AddressLine1 { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? AddressLine2 { get; set; }

    [Required]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string State { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string PostalCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Country { get; set; } = string.Empty;

    public bool IsDefault { get; set; }
}

public class CreateOrderRequestDto
{
    public int? DeliveryAddressId { get; set; }
    public CreateDeliveryAddressRequestDto? NewDeliveryAddress { get; set; }

    public int? PrescriptionId { get; set; }

    [Required]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;

    /// <summary>
    /// Development mock payment outcome toggle (never stores card credentials).
    /// </summary>
    public bool SimulatePaymentFailure { get; set; } = false;

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class OrderItemResponseDto
{
    public int OrderItemId { get; set; }
    public int MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal SubTotal { get; set; }
    public bool IsPrescriptionRequired { get; set; }
}

public class PaymentResponseDto
{
    public int PaymentId { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? TransactionReference { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public DateTime? PaidAt { get; set; }
    public string? FailureReason { get; set; }
}

public class OrderResponseDto
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public bool RequiresPrescription { get; set; }
    public int? PrescriptionId { get; set; }
    public string? PrescriptionReference { get; set; }
    public string? PrescriptionStatus { get; set; }
    public string DeliveryRecipient { get; set; } = string.Empty;
    public string DeliveryPhone { get; set; } = string.Empty;
    public string DeliveryAddressSnapshot { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public List<OrderItemResponseDto> Items { get; set; } = new();
    public PaymentResponseDto? Payment { get; set; }
}

public class UpdateOrderStatusRequestDto
{
    [Required]
    public OrderStatus Status { get; set; }
}

public class AttachPrescriptionRequestDto
{
    [Range(1, int.MaxValue)]
    public int PrescriptionId { get; set; }
}
