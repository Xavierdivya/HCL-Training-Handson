using PharmacyOrdering.Api.DTOs.Medicines;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Services.Implementations;

public class MedicineService : IMedicineService
{
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> AllowedImageContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    private readonly IMedicineRepository _repository;
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    public MedicineService(
        IMedicineRepository repository,
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        _repository = repository;
        _environment = environment;
        _configuration = configuration;
    }

    public async Task<PagedResultDto<MedicineResponseDto>> SearchAsync(MedicineSearchRequestDto request)
    {
        var (items, totalCount) = await _repository.SearchAsync(request);
        var stockByMed = await _repository.GetAvailableStockByMedicineIdsAsync(items.Select(m => m.MedicineId));

        return new PagedResultDto<MedicineResponseDto>
        {
            Items = items.Select(m => MapToDto(m, stockByMed.GetValueOrDefault(m.MedicineId, 0))).ToList(),
            TotalCount = totalCount,
            Page = Math.Max(1, request.Page),
            PageSize = Math.Clamp(request.PageSize, 1, 100)
        };
    }

    public async Task<MedicineResponseDto?> GetByIdAsync(int medicineId, bool includeInactive = false)
    {
        var medicine = await _repository.GetByIdAsync(medicineId, includeInactive);
        if (medicine == null)
            return null;

        var stock = await _repository.GetAvailableStockAsync(medicine.MedicineId);
        return MapToDto(medicine, stock);
    }

    public async Task<MedicineResponseDto> CreateAsync(CreateMedicineRequestDto request)
    {
        if (!await _repository.CategoryExistsAsync(request.CategoryId))
            throw new ArgumentException("Selected category does not exist.");

        var sku = request.SKU.Trim().ToUpperInvariant();
        if (await _repository.ExistsBySkuAsync(sku))
            throw new InvalidOperationException($"A medicine with SKU '{sku}' already exists.");

        var medicine = new Medicine
        {
            Name = request.Name.Trim(),
            GenericName = request.GenericName.Trim(),
            BrandName = request.BrandName.Trim(),
            Description = request.Description.Trim(),
            CategoryId = request.CategoryId,
            SKU = sku,
            Price = request.Price,
            IsPrescriptionRequired = request.IsPrescriptionRequired,
            RequiresSpecialAuthorization = request.RequiresSpecialAuthorization,
            IsFeatured = request.IsFeatured,
            IsPopular = request.IsPopular,
            IsActive = request.IsActive,
            LowStockThreshold = request.LowStockThreshold,
            ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(medicine);
        await _repository.SaveChangesAsync();

        var created = await _repository.GetByIdAsync(medicine.MedicineId, includeInactive: true)
            ?? throw new InvalidOperationException("Medicine created but could not be loaded.");

        return MapToDto(created, 0);
    }

    public async Task<MedicineResponseDto?> UpdateAsync(int medicineId, UpdateMedicineRequestDto request)
    {
        var medicine = await _repository.GetByIdAsync(medicineId, includeInactive: true);
        if (medicine == null)
            return null;

        if (!await _repository.CategoryExistsAsync(request.CategoryId))
            throw new ArgumentException("Selected category does not exist.");

        var sku = request.SKU.Trim().ToUpperInvariant();
        if (await _repository.ExistsBySkuAsync(sku, medicineId))
            throw new InvalidOperationException($"Another medicine with SKU '{sku}' already exists.");

        medicine.Name = request.Name.Trim();
        medicine.GenericName = request.GenericName.Trim();
        medicine.BrandName = request.BrandName.Trim();
        medicine.Description = request.Description.Trim();
        medicine.CategoryId = request.CategoryId;
        medicine.SKU = sku;
        medicine.Price = request.Price;
        medicine.IsPrescriptionRequired = request.IsPrescriptionRequired;
        medicine.RequiresSpecialAuthorization = request.RequiresSpecialAuthorization;
        medicine.IsFeatured = request.IsFeatured;
        medicine.IsPopular = request.IsPopular;
        medicine.IsActive = request.IsActive;
        medicine.LowStockThreshold = request.LowStockThreshold;
        if (!string.IsNullOrWhiteSpace(request.ImageUrl))
            medicine.ImageUrl = request.ImageUrl.Trim();
        medicine.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync();

        var reloaded = await _repository.GetByIdAsync(medicineId, includeInactive: true)!;
        var stock = await _repository.GetAvailableStockAsync(medicineId);
        return MapToDto(reloaded!, stock);
    }

    public async Task<bool> DeleteOrDeactivateAsync(int medicineId)
    {
        var medicine = await _repository.GetByIdAsync(medicineId, includeInactive: true);
        if (medicine == null)
            return false;

        if (await _repository.HasOrderOrCartReferencesAsync(medicineId))
        {
            medicine.IsActive = false;
            medicine.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            _repository.Remove(medicine);
        }

        await _repository.SaveChangesAsync();
        return true;
    }

    public async Task<string?> UploadImageAsync(int medicineId, IFormFile file)
    {
        var medicine = await _repository.GetByIdAsync(medicineId, includeInactive: true);
        if (medicine == null)
            return null;

        if (file == null || file.Length == 0)
            throw new ArgumentException("Image file is required.");

        var maxBytes = _configuration.GetValue<long?>("StorageSettings:MaxMedicineImageSizeBytes") ?? 3_145_728;
        if (file.Length > maxBytes)
            throw new ArgumentException($"Image size exceeds maximum allowed {maxBytes / (1024 * 1024)} MB.");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedImageExtensions.Contains(ext))
            throw new ArgumentException("Only JPG, JPEG, PNG, and WEBP images are allowed.");

        if (!AllowedImageContentTypes.Contains(file.ContentType))
            throw new ArgumentException("Invalid image MIME type.");

        await using var stream = file.OpenReadStream();
        if (!await HasValidImageSignatureAsync(stream, ext))
            throw new ArgumentException("Uploaded file contents do not match a valid image signature.");

        stream.Position = 0;

        var relativeFolder = _configuration["StorageSettings:MedicineImagesFolder"] ?? "wwwroot/uploads/medicines";
        var targetFolder = Path.Combine(_environment.ContentRootPath, relativeFolder);
        Directory.CreateDirectory(targetFolder);

        var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(targetFolder, fileName);

        await using (var outStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await stream.CopyToAsync(outStream);
        }

        medicine.ImageUrl = $"/uploads/medicines/{fileName}";
        medicine.UpdatedAt = DateTime.UtcNow;
        await _repository.SaveChangesAsync();

        return medicine.ImageUrl;
    }

    private static async Task<bool> HasValidImageSignatureAsync(Stream stream, string ext)
    {
        var header = new byte[12];
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
        if (read < 4) return false;

        return ext.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".webp" => read >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                       && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };
    }

    private static MedicineResponseDto MapToDto(Medicine m, int availableStock) => new()
    {
        MedicineId = m.MedicineId,
        Name = m.Name,
        GenericName = m.GenericName,
        BrandName = m.BrandName,
        Description = m.Description,
        CategoryId = m.CategoryId,
        CategoryName = m.Category?.Name ?? string.Empty,
        SKU = m.SKU,
        Price = m.Price,
        IsPrescriptionRequired = m.IsPrescriptionRequired,
        RequiresSpecialAuthorization = m.RequiresSpecialAuthorization,
        IsFeatured = m.IsFeatured,
        IsPopular = m.IsPopular,
        IsActive = m.IsActive,
        ImageUrl = m.ImageUrl,
        AvailableStock = availableStock,
        LowStockThreshold = m.LowStockThreshold
    };
}
