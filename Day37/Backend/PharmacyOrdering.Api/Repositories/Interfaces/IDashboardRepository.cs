using PharmacyOrdering.Api.DTOs.Admin;

namespace PharmacyOrdering.Api.Repositories.Interfaces;

public interface IDashboardRepository
{
    Task<AdminDashboardStatsDto> GetAdminStatsAsync(DateOnly today, DateOnly nearExpiryCutoff);
    Task<PharmacistDashboardStatsDto> GetPharmacistStatsAsync();
}
