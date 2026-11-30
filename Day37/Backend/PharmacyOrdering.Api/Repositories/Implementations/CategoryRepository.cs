using Microsoft.EntityFrameworkCore;
using PharmacyOrdering.Api.Data;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;

namespace PharmacyOrdering.Api.Repositories.Implementations;

public class CategoryRepository : ICategoryRepository
{
    private readonly ApplicationDbContext _db;

    public CategoryRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<MedicineCategory>> GetAllAsync(bool includeInactive)
    {
        var query = _db.MedicineCategories
            .Include(c => c.Medicines.Where(m => m.IsActive))
            .AsQueryable();

        if (!includeInactive)
            query = query.Where(c => c.IsActive);

        return await query.OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<MedicineCategory?> GetByIdAsync(int categoryId)
    {
        return await _db.MedicineCategories
            .Include(c => c.Medicines)
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId);
    }

    public async Task<bool> ExistsByNameOrSlugAsync(string name, string slug, int? excludeCategoryId = null)
    {
        var normalizedName = name.Trim().ToLower();
        var normalizedSlug = slug.Trim().ToLower();

        return await _db.MedicineCategories.AnyAsync(c =>
            (!excludeCategoryId.HasValue || c.CategoryId != excludeCategoryId.Value) &&
            (c.Name.ToLower() == normalizedName || c.Slug.ToLower() == normalizedSlug));
    }

    public async Task<bool> HasMedicinesAsync(int categoryId)
    {
        return await _db.Medicines.AnyAsync(m => m.CategoryId == categoryId);
    }

    public async Task AddAsync(MedicineCategory category)
    {
        await _db.MedicineCategories.AddAsync(category);
    }

    public void Remove(MedicineCategory category)
    {
        _db.MedicineCategories.Remove(category);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }
}
