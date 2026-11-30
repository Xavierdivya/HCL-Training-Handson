using System.ComponentModel.DataAnnotations;

namespace PharmacyOrdering.Api.DTOs.Medicines;

public class MedicineResponseDto
{
    public int MedicineId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string GenericName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool IsPrescriptionRequired { get; set; }
    public bool RequiresSpecialAuthorization { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsPopular { get; set; }
    public bool IsActive { get; set; }
    public string? ImageUrl { get; set; }
    public int AvailableStock { get; set; }
    public int LowStockThreshold { get; set; }
    public bool IsInStock => AvailableStock > 0;
    public bool IsLowStock => AvailableStock > 0 && AvailableStock <= LowStockThreshold;
}

public class MedicineSearchRequestDto
{
    public string? Search { get; set; }
    public string? Brand { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool? PrescriptionRequired { get; set; }
    public bool? FeaturedOnly { get; set; }
    public bool? PopularOnly { get; set; }
    public bool IncludeInactive { get; set; } = false;
    public string SortBy { get; set; } = "name_asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
}

public class CreateMedicineRequestDto
{
    [Required]
    [MaxLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(160)]
    public string GenericName { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string BrandName { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Required]
    [MaxLength(50)]
    public string SKU { get; set; } = string.Empty;

    [Range(0.01, 100000)]
    public decimal Price { get; set; }

    public bool IsPrescriptionRequired { get; set; }
    public bool RequiresSpecialAuthorization { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsPopular { get; set; }
    public bool IsActive { get; set; } = true;

    [Range(0, 10000)]
    public int LowStockThreshold { get; set; } = 10;

    [MaxLength(500)]
    public string? ImageUrl { get; set; }
}

public class UpdateMedicineRequestDto : CreateMedicineRequestDto
{
}
