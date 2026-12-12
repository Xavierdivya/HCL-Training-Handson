using System.ComponentModel.DataAnnotations;

namespace ECommerceAPI.Models;

public sealed class Address
{
    public int AddressId { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    [Required, StringLength(150)] public string Street { get; set; } = string.Empty;
    [Required, StringLength(50)] public string City { get; set; } = string.Empty;
    [Required, StringLength(50)] public string State { get; set; } = string.Empty;
    [Required, StringLength(10)] public string PostalCode { get; set; } = string.Empty;
}
