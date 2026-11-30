using PharmacyOrdering.Api.DTOs.Medicines;
using PharmacyOrdering.Api.Models;

namespace PharmacyOrdering.Api.Repositories.Interfaces;

public interface IMedicineRepository
{
    Task<(List<Medicine> Items, int TotalCount)> SearchAsync(MedicineSearchRequestDto request);
    Task<Medicine?> GetByIdAsync(int medicineId, bool includeInactive = false);
    Task<bool> ExistsBySkuAsync(string sku, int? excludeMedicineId = null);
    Task<bool> CategoryExistsAsync(int categoryId);
    Task<bool> HasOrderOrCartReferencesAsync(int medicineId);
    Task<Dictionary<int, int>> GetAvailableStockByMedicineIdsAsync(IEnumerable<int> medicineIds);
    Task<int> GetAvailableStockAsync(int medicineId);
    Task AddAsync(Medicine medicine);
    void Remove(Medicine medicine);
    Task SaveChangesAsync();
}
