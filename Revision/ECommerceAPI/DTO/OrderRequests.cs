using System.ComponentModel.DataAnnotations;

namespace ECommerceAPI.DTO;

public sealed class CheckoutRequest
{
    [Required, StringLength(150, MinimumLength = 5)] public string Street { get; set; } = string.Empty;
    [Required, StringLength(50, MinimumLength = 2)] public string City { get; set; } = string.Empty;
    [Required, StringLength(50, MinimumLength = 2)] public string State { get; set; } = string.Empty;
    [Required, StringLength(10, MinimumLength = 3), RegularExpression("^[A-Za-z0-9 -]+$")] public string PostalCode { get; set; } = string.Empty;
    [Required, RegularExpression("^(COD|NetBanking|Card|UPI)$")] public string PaymentMethod { get; set; } = string.Empty;
}

public sealed class OrderStatusRequest
{
    [Required, RegularExpression("^(Confirmed|Shipped|Delivered)$")] public string Status { get; set; } = string.Empty;
}

public sealed record OrderLineResponse(int ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);
public sealed record OrderAddressResponse(string Street, string City, string State, string PostalCode);
public sealed record OrderPaymentResponse(string Method, string Status, decimal Amount);

public sealed class OrderResponse
{
    public int OrderId { get; init; }
    public DateTime? OrderDate { get; init; }
    public string Status { get; init; } = string.Empty;
    public decimal Total { get; init; }
    public OrderAddressResponse? Address { get; init; }
    public IReadOnlyList<OrderLineResponse> Items { get; init; } = Array.Empty<OrderLineResponse>();
    public OrderPaymentResponse? Payment { get; init; }
}

public sealed record OrderOperationResult(int StatusCode, string Message, OrderResponse? Order = null);
