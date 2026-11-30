using PharmacyOrdering.Api.DTOs.Admin;
using PharmacyOrdering.Api.Repositories.Interfaces;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Services.Implementations;

public class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _repository;

    public DashboardService(IDashboardRepository repository)
    {
        _repository = repository;
    }

    public Task<AdminDashboardStatsDto> GetAdminStatsAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return _repository.GetAdminStatsAsync(today, today.AddDays(60));
    }

    public Task<PharmacistDashboardStatsDto> GetPharmacistStatsAsync()
    {
        return _repository.GetPharmacistStatsAsync();
    }
}
