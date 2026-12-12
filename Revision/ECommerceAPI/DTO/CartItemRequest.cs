using System.ComponentModel.DataAnnotations;

namespace ECommerceAPI.DTO;

public sealed class CartItemRequest
{
    [Range(1, int.MaxValue)] public int ProductId { get; set; }
    [Range(1, 999)] public int Quantity { get; set; }
}

public sealed class CartQuantityRequest
{
    [Range(1, 999)] public int Quantity { get; set; }
}

public sealed class CartResponse
{
    public IReadOnlyList<CartLineResponse> Items { get; init; } = Array.Empty<CartLineResponse>();
    public decimal Total { get; init; }
}

public sealed class CartLineResponse
{
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public int StockQuantity { get; init; }
    public int Quantity { get; init; }
    public decimal LineTotal => UnitPrice * Quantity;
}
