using System.ComponentModel.DataAnnotations;

namespace PharmacyOrdering.Api.Models;

public class CartItem
{
    [Key]
    public int CartItemId { get; set; }

    public int CartId { get; set; }
    public Cart Cart { get; set; } = null!;

    public int MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;

    public int Quantity { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
