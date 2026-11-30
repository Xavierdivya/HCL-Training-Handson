using System.ComponentModel.DataAnnotations;

namespace PharmacyOrdering.Api.DTOs.Cart;

public class CartItemResponseDto
{
    public int CartItemId { get; set; }
    public int MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string GenericName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
    public int AvailableStock { get; set; }
    public bool IsPrescriptionRequired { get; set; }
    public bool RequiresSpecialAuthorization { get; set; }
}

public class CartResponseDto
{
    public int CartId { get; set; }
    public List<CartItemResponseDto> Items { get; set; } = new();
    public int TotalItems { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Total { get; set; }
    public bool RequiresPrescription { get; set; }
}

public class AddCartItemRequestDto
{
    [Range(1, int.MaxValue)]
    public int MedicineId { get; set; }

    [Range(1, 500)]
    public int Quantity { get; set; } = 1;
}

public class UpdateCartItemRequestDto
{
    [Range(1, 500)]
    public int Quantity { get; set; }
}
