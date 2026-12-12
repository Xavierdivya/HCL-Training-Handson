namespace ECommerceAPI.Models;

public sealed class Order
{
    public int OrderId { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int AddressId { get; set; }
    public Address? Address { get; set; }
    public DateTime? OrderDate { get; set; }
    public string OrderStatus { get; set; } = "Pending";
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
}
