
using System.ComponentModel.DataAnnotations;

namespace ECommerceAPI.Models;

public class User
{
    public int UserId { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(Admin|Customer)$")]
    public string Role { get; set; } = "Customer";

    public bool IsActive { get; set; } = true;
}