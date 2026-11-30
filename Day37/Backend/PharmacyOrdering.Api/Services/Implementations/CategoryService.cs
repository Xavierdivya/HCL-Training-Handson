using System.Text.RegularExpressions;
using PharmacyOrdering.Api.DTOs.Categories;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Services.Implementations;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _repository;

    public CategoryService(ICategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<CategoryResponseDto>> GetAllAsync(bool includeInactive = false)
    {
        var categories = await _repository.GetAllAsync(includeInactive);
        return categories.Select(MapToDto).ToList();
    }

    public async Task<CategoryResponseDto?> GetByIdAsync(int categoryId)
    {
        var category = await _repository.GetByIdAsync(categoryId);
        return category == null ? null : MapToDto(category);
    }

    public async Task<CategoryResponseDto> CreateAsync(CreateCategoryRequestDto request)
    {
        var name = request.Name.Trim();
        var slug = GenerateSlug(name);

        if (await _repository.ExistsByNameOrSlugAsync(name, slug))
            throw new InvalidOperationException($"A category named '{name}' already exists.");

        var category = new MedicineCategory
        {
            Name = name,
            Slug = slug,
            Description = request.Description.Trim(),
            IconName = string.IsNullOrWhiteSpace(request.IconName) ? "pill" : request.IconName.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(category);
        await _repository.SaveChangesAsync();

        return MapToDto(category);
    }

    public async Task<CategoryResponseDto?> UpdateAsync(int categoryId, UpdateCategoryRequestDto request)
    {
        var category = await _repository.GetByIdAsync(categoryId);
        if (category == null)
            return null;

        var name = request.Name.Trim();
        var slug = GenerateSlug(name);

        if (await _repository.ExistsByNameOrSlugAsync(name, slug, categoryId))
            throw new InvalidOperationException($"Another category named '{name}' already exists.");

        category.Name = name;
        category.Slug = slug;
        category.Description = request.Description.Trim();
        category.IconName = string.IsNullOrWhiteSpace(request.IconName) ? "pill" : request.IconName.Trim();
        category.IsActive = request.IsActive;

        await _repository.SaveChangesAsync();
        return MapToDto(category);
    }

    public async Task<bool> DeleteAsync(int categoryId)
    {
        var category = await _repository.GetByIdAsync(categoryId);
        if (category == null)
            return false;

        if (await _repository.HasMedicinesAsync(categoryId))
            throw new InvalidOperationException("Cannot delete a category that has medicines assigned. Reassign or deactivate it instead.");

        _repository.Remove(category);
        await _repository.SaveChangesAsync();
        return true;
    }

    private static string GenerateSlug(string name)
    {
        var lower = name.ToLowerInvariant().Trim();
        var cleaned = Regex.Replace(lower, @"[^a-z0-9\s-]", "");
        return Regex.Replace(cleaned, @"\s+", "-").Trim('-');
    }

    private static CategoryResponseDto MapToDto(MedicineCategory c) => new()
    {
        CategoryId = c.CategoryId,
        Name = c.Name,
        Slug = c.Slug,
        Description = c.Description,
        IconName = c.IconName,
        IsActive = c.IsActive,
        MedicineCount = c.Medicines.Count(m => m.IsActive)
    };
}
