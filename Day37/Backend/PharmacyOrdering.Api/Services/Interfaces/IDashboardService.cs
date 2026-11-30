using PharmacyOrdering.Api.DTOs.Admin;

namespace PharmacyOrdering.Api.Services.Interfaces;

public interface IDashboardService
{
    Task<AdminDashboardStatsDto> GetAdminStatsAsync();
    Task<PharmacistDashboardStatsDto> GetPharmacistStatsAsync();
}
