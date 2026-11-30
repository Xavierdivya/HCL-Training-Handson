using PharmacyOrdering.Api.DTOs.Prescriptions;
using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Services.Implementations;

public class PrescriptionService : IPrescriptionService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".jpg", ".jpeg", ".png"
    };

    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf", "image/jpeg", "image/jpg", "image/png"
    };

    private readonly IPrescriptionRepository _prescriptionRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IInventoryService _inventoryService;
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PrescriptionService> _logger;

    public PrescriptionService(
        IPrescriptionRepository prescriptionRepository,
        IOrderRepository orderRepository,
        IInventoryService inventoryService,
        IWebHostEnvironment environment,
        IConfiguration configuration,
        ILogger<PrescriptionService> logger)
    {
        _prescriptionRepository = prescriptionRepository;
        _orderRepository = orderRepository;
        _inventoryService = inventoryService;
        _environment = environment;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<PrescriptionResponseDto> UploadAsync(string userId, IFormFile file, string? patientNotes)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("A valid prescription file is required.");

        var maxBytes = _configuration.GetValue<long?>("StorageSettings:MaxPrescriptionSizeBytes") ?? 5_242_880;
        if (file.Length > maxBytes)
            throw new ArgumentException($"Prescription file size must not exceed {maxBytes / (1024 * 1024)} MB.");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            throw new ArgumentException("Only PDF, JPG, JPEG, and PNG prescription files are supported.");

        if (!AllowedMimeTypes.Contains(file.ContentType))
            throw new ArgumentException("Unsupported prescription MIME type.");

        await using var stream = file.OpenReadStream();
        if (!await HasValidMagicBytesAsync(stream, ext))
            throw new ArgumentException("File contents do not match the declared file format.");

        stream.Position = 0;

        var storageRoot = GetStorageDirectory();
        Directory.CreateDirectory(storageRoot);

        var storedFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(storageRoot, storedFileName);

        await using (var target = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await stream.CopyToAsync(target);
        }

        var safeOriginalName = Path.GetFileName(file.FileName);
        if (safeOriginalName.Length > 200)
            safeOriginalName = safeOriginalName[..200];

        var prescription = new Prescription
        {
            ReferenceNumber = $"RX-{Guid.NewGuid():N}"[..12].ToUpperInvariant(),
            UserId = userId,
            StoredFileName = storedFileName,
            OriginalFileName = safeOriginalName,
            ContentType = NormalizeContentType(ext),
            FileSizeBytes = file.Length,
            Status = PrescriptionStatus.Pending,
            PatientNotes = string.IsNullOrWhiteSpace(patientNotes) ? null : patientNotes.Trim(),
            UploadedAt = DateTime.UtcNow
        };

        await _prescriptionRepository.AddAsync(prescription);
        await _prescriptionRepository.SaveChangesAsync();

        // Log only non-PHI identifiers
        _logger.LogInformation("Prescription {ReferenceNumber} uploaded with status Pending", prescription.ReferenceNumber);

        var saved = await _prescriptionRepository.GetByIdAsync(prescription.PrescriptionId) ?? prescription;
        return MapToDto(saved);
    }

    public async Task<List<PrescriptionResponseDto>> GetMyPrescriptionsAsync(string userId)
    {
        var items = await _prescriptionRepository.GetByUserIdAsync(userId);
        return items.Select(MapToDto).ToList();
    }

    public async Task<List<PrescriptionResponseDto>> GetAllAsync(PrescriptionStatus? status = null)
    {
        var items = await _prescriptionRepository.GetAllAsync(status);
        return items.Select(MapToDto).ToList();
    }

    public async Task<PrescriptionResponseDto?> GetByIdAuthorizedAsync(int prescriptionId, string userId, bool isPharmacist)
    {
        var prescription = await _prescriptionRepository.GetByIdAsync(prescriptionId);
        if (prescription == null)
            return null;

        if (!isPharmacist && prescription.UserId != userId)
            throw new UnauthorizedAccessException("You are not authorized to view this prescription.");

        return MapToDto(prescription);
    }

    public async Task<PrescriptionFileResult?> GetFileAuthorizedAsync(int prescriptionId, string userId, bool isPharmacist)
    {
        var prescription = await _prescriptionRepository.GetByIdAsync(prescriptionId);
        if (prescription == null)
            return null;

        if (!isPharmacist && prescription.UserId != userId)
            throw new UnauthorizedAccessException("You are not authorized to access this prescription document.");

        var fullPath = Path.Combine(GetStorageDirectory(), prescription.StoredFileName);
        if (!File.Exists(fullPath))
            throw new KeyNotFoundException("Prescription file was not found in private storage.");

        var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return new PrescriptionFileResult(fileStream, prescription.ContentType, prescription.OriginalFileName);
    }

    public async Task<PrescriptionResponseDto?> ReviewAsync(
        int prescriptionId,
        string pharmacistUserId,
        ReviewPrescriptionRequestDto request)
    {
        if (!Enum.IsDefined(typeof(PrescriptionStatus), request.Status) ||
            request.Status == PrescriptionStatus.Pending)
        {
            throw new ArgumentException("Pharmacist review status must be UnderReview, Approved, Rejected, or RequiresCorrection.");
        }

        if ((request.Status == PrescriptionStatus.Rejected || request.Status == PrescriptionStatus.RequiresCorrection) &&
            string.IsNullOrWhiteSpace(request.RejectionReason))
        {
            throw new ArgumentException("A clear reason is required when rejecting or requesting correction.");
        }

        await using var transaction = await _orderRepository.BeginTransactionAsync();

        var prescription = await _prescriptionRepository.GetByIdAsync(prescriptionId);
        if (prescription == null)
            return null;

        prescription.Status = request.Status;
        prescription.PharmacistNotes = string.IsNullOrWhiteSpace(request.PharmacistNotes) ? null : request.PharmacistNotes.Trim();
        prescription.RejectionReason = request.Status is PrescriptionStatus.Rejected or PrescriptionStatus.RequiresCorrection
            ? request.RejectionReason?.Trim()
            : null;
        prescription.ReviewedByUserId = pharmacistUserId;
        prescription.ReviewedAt = DateTime.UtcNow;

        var linkedOrders = await _orderRepository.GetOrdersByPrescriptionIdAsync(prescription.PrescriptionId);

        foreach (var order in linkedOrders.Where(o => o.OrderStatus == OrderStatus.PrescriptionReviewPending))
        {
            if (request.Status == PrescriptionStatus.Approved)
            {
                await _inventoryService.DeductStockForOrderAsync(order, pharmacistUserId);
                order.OrderStatus = OrderStatus.Approved;
                order.UpdatedAt = DateTime.UtcNow;
            }
            else if (request.Status == PrescriptionStatus.Rejected)
            {
                order.OrderStatus = OrderStatus.Rejected;
                if (order.PaymentStatus == PaymentStatus.Paid)
                {
                    order.PaymentStatus = PaymentStatus.Refunded;
                    if (order.Payment != null)
                        order.Payment.PaymentStatus = PaymentStatus.Refunded;
                }
                order.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _prescriptionRepository.SaveChangesAsync();
        await transaction.CommitAsync();

        _logger.LogInformation(
            "Prescription {ReferenceNumber} reviewed with status {Status} by Pharmacist {PharmacistId}",
            prescription.ReferenceNumber,
            prescription.Status,
            pharmacistUserId);

        var reloaded = await _prescriptionRepository.GetByIdAsync(prescription.PrescriptionId) ?? prescription;
        return MapToDto(reloaded);
    }

    private string GetStorageDirectory()
    {
        var relative = _configuration["StorageSettings:PrescriptionFolder"] ?? "PrivateStorage/prescriptions";
        return Path.Combine(_environment.ContentRootPath, relative);
    }

    private static string NormalizeContentType(string ext) => ext.ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        _ => "image/jpeg"
    };

    private static async Task<bool> HasValidMagicBytesAsync(Stream stream, string ext)
    {
        var header = new byte[8];
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
        if (read < 4) return false;

        return ext.ToLowerInvariant() switch
        {
            ".pdf" => header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46, // %PDF
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                      && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            _ => false
        };
    }

    private static PrescriptionResponseDto MapToDto(Prescription p) => new()
    {
        PrescriptionId = p.PrescriptionId,
        ReferenceNumber = p.ReferenceNumber,
        CustomerId = p.UserId,
        CustomerName = p.User?.FullName ?? string.Empty,
        OriginalFileName = p.OriginalFileName,
        ContentType = p.ContentType,
        FileSizeBytes = p.FileSizeBytes,
        Status = p.Status.ToString(),
        PatientNotes = p.PatientNotes,
        PharmacistNotes = p.PharmacistNotes,
        RejectionReason = p.RejectionReason,
        ReviewedByName = p.ReviewedByUser?.FullName,
        ReviewedAt = p.ReviewedAt,
        UploadedAt = p.UploadedAt,
        AssociatedOrders = p.Orders.Select(o => new PrescriptionOrderSummaryDto
        {
            OrderId = o.OrderId,
            OrderNumber = o.OrderNumber,
            OrderStatus = o.OrderStatus.ToString(),
            TotalAmount = o.TotalAmount,
            Items = o.Items.Select(i => new PrescriptionOrderItemSummaryDto
            {
                MedicineId = i.MedicineId,
                MedicineName = i.Medicine?.Name ?? string.Empty,
                Quantity = i.Quantity,
                IsPrescriptionRequired = i.IsPrescriptionRequired
            }).ToList()
        }).ToList()
    };
}
