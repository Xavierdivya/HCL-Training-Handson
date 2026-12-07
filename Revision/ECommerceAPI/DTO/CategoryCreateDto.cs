
using System.ComponentModel.DataAnnotations;

namespace ECommerceAPI.DTO
{
    public class CategoryCreateDto
    {
        [Required]
        [StringLength(100)]
        public string CategoryName { get; set; } = string.Empty;

        [StringLength(255)]
        public string? Description { get; set; }
    }
}
