using PharmacyOrdering.Api.Models;

namespace PharmacyOrdering.Api.Repositories.Interfaces;

public interface ICategoryRepository
{
    Task<List<MedicineCategory>> GetAllAsync(bool includeInactive);
    Task<MedicineCategory?> GetByIdAsync(int categoryId);
    Task<bool> ExistsByNameOrSlugAsync(string name, string slug, int? excludeCategoryId = null);
    Task<bool> HasMedicinesAsync(int categoryId);
    Task AddAsync(MedicineCategory category);
    void Remove(MedicineCategory category);
    Task SaveChangesAsync();
}
