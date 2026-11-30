using PharmacyOrdering.Api.DTOs.Medicines;

namespace PharmacyOrdering.Api.Services.Interfaces;

public interface IMedicineService
{
    Task<PagedResultDto<MedicineResponseDto>> SearchAsync(MedicineSearchRequestDto request);
    Task<MedicineResponseDto?> GetByIdAsync(int medicineId, bool includeInactive = false);
    Task<MedicineResponseDto> CreateAsync(CreateMedicineRequestDto request);
    Task<MedicineResponseDto?> UpdateAsync(int medicineId, UpdateMedicineRequestDto request);
    Task<bool> DeleteOrDeactivateAsync(int medicineId);
    Task<string?> UploadImageAsync(int medicineId, IFormFile file);
}
