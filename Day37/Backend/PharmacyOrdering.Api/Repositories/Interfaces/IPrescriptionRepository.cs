using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Models;

namespace PharmacyOrdering.Api.Repositories.Interfaces;

public interface IPrescriptionRepository
{
    Task<List<Prescription>> GetByUserIdAsync(string userId);
    Task<List<Prescription>> GetAllAsync(PrescriptionStatus? status = null);
    Task<Prescription?> GetByIdAsync(int prescriptionId);
    Task<Prescription?> GetByIdForUserAsync(int prescriptionId, string userId);
    Task AddAsync(Prescription prescription);
    Task SaveChangesAsync();
}
