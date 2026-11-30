using Microsoft.EntityFrameworkCore;
using PharmacyOrdering.Api.Data;
using PharmacyOrdering.Api.DTOs.Medicines;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;

namespace PharmacyOrdering.Api.Repositories.Implementations;

public class MedicineRepository : IMedicineRepository
{
    private readonly ApplicationDbContext _db;

    public MedicineRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<(List<Medicine> Items, int TotalCount)> SearchAsync(MedicineSearchRequestDto request)
    {
        var query = _db.Medicines
            .Include(m => m.Category)
            .AsQueryable();

        if (!request.IncludeInactive)
        {
            query = query.Where(m => m.IsActive && m.Category.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            query = query.Where(m =>
                m.Name.ToLower().Contains(term) ||
                m.GenericName.ToLower().Contains(term) ||
                m.BrandName.ToLower().Contains(term) ||
                m.SKU.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(request.Brand))
        {
            var brand = request.Brand.Trim().ToLower();
            query = query.Where(m => m.BrandName.ToLower().Contains(brand));
        }

        if (request.CategoryId.HasValue)
        {
            query = query.Where(m => m.CategoryId == request.CategoryId.Value);
        }

        if (request.MinPrice.HasValue)
        {
            query = query.Where(m => m.Price >= request.MinPrice.Value);
        }

        if (request.MaxPrice.HasValue)
        {
            query = query.Where(m => m.Price <= request.MaxPrice.Value);
        }

        if (request.PrescriptionRequired.HasValue)
        {
            query = query.Where(m => m.IsPrescriptionRequired == request.PrescriptionRequired.Value);
        }

        if (request.FeaturedOnly == true)
        {
            query = query.Where(m => m.IsFeatured);
        }

        if (request.PopularOnly == true)
        {
            query = query.Where(m => m.IsPopular);
        }

        query = request.SortBy?.ToLowerInvariant() switch
        {
            "price_asc" => query.OrderBy(m => m.Price).ThenBy(m => m.Name),
            "price_desc" => query.OrderByDescending(m => m.Price).ThenBy(m => m.Name),
            "name_desc" => query.OrderByDescending(m => m.Name),
            "newest" => query.OrderByDescending(m => m.CreatedAt),
            _ => query.OrderBy(m => m.Name)
        };

        var totalCount = await query.CountAsync();
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<Medicine?> GetByIdAsync(int medicineId, bool includeInactive = false)
    {
        var query = _db.Medicines
            .Include(m => m.Category)
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(m => m.IsActive);
        }

        return await query.FirstOrDefaultAsync(m => m.MedicineId == medicineId);
    }

    public async Task<bool> ExistsBySkuAsync(string sku, int? excludeMedicineId = null)
    {
        var normalized = sku.Trim().ToLower();
        return await _db.Medicines.AnyAsync(m =>
            (!excludeMedicineId.HasValue || m.MedicineId != excludeMedicineId.Value) &&
            m.SKU.ToLower() == normalized);
    }

    public async Task<bool> CategoryExistsAsync(int categoryId)
    {
        return await _db.MedicineCategories.AnyAsync(c => c.CategoryId == categoryId);
    }

    public async Task<bool> HasOrderOrCartReferencesAsync(int medicineId)
    {
        return await _db.OrderItems.AnyAsync(oi => oi.MedicineId == medicineId) ||
               await _db.CartItems.AnyAsync(ci => ci.MedicineId == medicineId);
    }

    public async Task<Dictionary<int, int>> GetAvailableStockByMedicineIdsAsync(IEnumerable<int> medicineIds)
    {
        var ids = medicineIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, int>();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return await _db.MedicineBatches
            .Where(b => ids.Contains(b.MedicineId) && b.IsActive && b.AvailableQuantity > 0 && b.ExpiryDate > today)
            .GroupBy(b => b.MedicineId)
            .Select(g => new { MedicineId = g.Key, Total = g.Sum(x => x.AvailableQuantity) })
            .ToDictionaryAsync(x => x.MedicineId, x => x.Total);
    }

    public async Task<int> GetAvailableStockAsync(int medicineId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return await _db.MedicineBatches
            .Where(b => b.MedicineId == medicineId && b.IsActive && b.AvailableQuantity > 0 && b.ExpiryDate > today)
            .SumAsync(b => b.AvailableQuantity);
    }

    public async Task AddAsync(Medicine medicine)
    {
        await _db.Medicines.AddAsync(medicine);
    }

    public void Remove(Medicine medicine)
    {
        _db.Medicines.Remove(medicine);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }
}
