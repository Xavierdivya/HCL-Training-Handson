using Microsoft.EntityFrameworkCore;
using PharmacyOrdering.Api.Data;
using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;

namespace PharmacyOrdering.Api.Repositories.Implementations;

public class PrescriptionRepository : IPrescriptionRepository
{
    private readonly ApplicationDbContext _db;

    public PrescriptionRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Prescription>> GetByUserIdAsync(string userId)
    {
        return await _db.Prescriptions
            .Include(p => p.User)
            .Include(p => p.ReviewedByUser)
            .Include(p => p.Orders)
                .ThenInclude(o => o.Items)
                    .ThenInclude(oi => oi.Medicine)
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.UploadedAt)
            .ToListAsync();
    }

    public async Task<List<Prescription>> GetAllAsync(PrescriptionStatus? status = null)
    {
        var query = _db.Prescriptions
            .Include(p => p.User)
            .Include(p => p.ReviewedByUser)
            .Include(p => p.Orders)
                .ThenInclude(o => o.Items)
                    .ThenInclude(oi => oi.Medicine)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        return await query
            .OrderByDescending(p => p.UploadedAt)
            .ToListAsync();
    }

    public async Task<Prescription?> GetByIdAsync(int prescriptionId)
    {
        return await _db.Prescriptions
            .Include(p => p.User)
            .Include(p => p.ReviewedByUser)
            .Include(p => p.Orders)
                .ThenInclude(o => o.Items)
                    .ThenInclude(oi => oi.Medicine)
            .FirstOrDefaultAsync(p => p.PrescriptionId == prescriptionId);
    }

    public async Task<Prescription?> GetByIdForUserAsync(int prescriptionId, string userId)
    {
        return await _db.Prescriptions
            .Include(p => p.User)
            .Include(p => p.ReviewedByUser)
            .Include(p => p.Orders)
                .ThenInclude(o => o.Items)
                    .ThenInclude(oi => oi.Medicine)
            .FirstOrDefaultAsync(p => p.PrescriptionId == prescriptionId && p.UserId == userId);
    }

    public async Task AddAsync(Prescription prescription)
    {
        await _db.Prescriptions.AddAsync(prescription);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }
}
