using System.ComponentModel.DataAnnotations;

namespace PharmacyOrdering.Api.Models;

public class OrderItem
{
    [Key]
    public int OrderItemId { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
    public decimal SubTotal { get; set; }

    public bool IsPrescriptionRequired { get; set; }
}
