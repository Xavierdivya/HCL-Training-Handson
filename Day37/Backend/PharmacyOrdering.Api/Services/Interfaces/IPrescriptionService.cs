using PharmacyOrdering.Api.DTOs.Prescriptions;
using PharmacyOrdering.Api.Enums;

namespace PharmacyOrdering.Api.Services.Interfaces;

public record PrescriptionFileResult(
    Stream Stream,
    string ContentType,
    string DownloadFileName);

public interface IPrescriptionService
{
    Task<PrescriptionResponseDto> UploadAsync(string userId, IFormFile file, string? patientNotes);
    Task<List<PrescriptionResponseDto>> GetMyPrescriptionsAsync(string userId);
    Task<List<PrescriptionResponseDto>> GetAllAsync(PrescriptionStatus? status = null);
    Task<PrescriptionResponseDto?> GetByIdAuthorizedAsync(int prescriptionId, string userId, bool isPharmacist);
    Task<PrescriptionFileResult?> GetFileAuthorizedAsync(int prescriptionId, string userId, bool isPharmacist);
    Task<PrescriptionResponseDto?> ReviewAsync(int prescriptionId, string pharmacistUserId, ReviewPrescriptionRequestDto request);
}
