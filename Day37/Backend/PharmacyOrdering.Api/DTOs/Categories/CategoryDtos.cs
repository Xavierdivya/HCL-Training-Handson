using System.ComponentModel.DataAnnotations;

namespace PharmacyOrdering.Api.DTOs.Categories;

public class CategoryResponseDto
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IconName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int MedicineCount { get; set; }
}

public class CreateCategoryRequestDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(50)]
    public string IconName { get; set; } = "pill";

    public bool IsActive { get; set; } = true;
}

public class UpdateCategoryRequestDto : CreateCategoryRequestDto
{
}
