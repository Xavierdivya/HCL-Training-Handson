using PharmacyOrdering.Api.DTOs.Categories;

namespace PharmacyOrdering.Api.Services.Interfaces;

public interface ICategoryService
{
    Task<List<CategoryResponseDto>> GetAllAsync(bool includeInactive = false);
    Task<CategoryResponseDto?> GetByIdAsync(int categoryId);
    Task<CategoryResponseDto> CreateAsync(CreateCategoryRequestDto request);
    Task<CategoryResponseDto?> UpdateAsync(int categoryId, UpdateCategoryRequestDto request);
    Task<bool> DeleteAsync(int categoryId);
}
