using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PrescriptionsController : ControllerBase
{
    private readonly IPrescriptionService _prescriptionService;

    public PrescriptionsController(IPrescriptionService prescriptionService)
    {
        _prescriptionService = prescriptionService;
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [EnableRateLimiting("UploadRateLimit")]
    [RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> Upload([FromForm] IFormFile file, [FromForm] string? patientNotes)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var created = await _prescriptionService.UploadAsync(userId, file, patientNotes);
        return CreatedAtAction(nameof(GetById), new { id = created.PrescriptionId }, created);
    }

    [HttpGet("my")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetMyPrescriptions()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var items = await _prescriptionService.GetMyPrescriptionsAsync(userId);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Customer,Pharmacist")]
    public async Task<IActionResult> GetById(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var isPharmacist = User.IsInRole("Pharmacist");
        var result = await _prescriptionService.GetByIdAuthorizedAsync(id, userId, isPharmacist);
        if (result == null)
            return NotFound(new { message = "Prescription not found." });

        return Ok(result);
    }

    [HttpGet("{id:int}/file")]
    [Authorize(Roles = "Customer,Pharmacist")]
    public async Task<IActionResult> DownloadFile(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var isPharmacist = User.IsInRole("Pharmacist");
        var fileResult = await _prescriptionService.GetFileAuthorizedAsync(id, userId, isPharmacist);
        if (fileResult == null)
            return NotFound(new { message = "Prescription not found." });

        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        return File(fileResult.Stream, fileResult.ContentType, fileResult.DownloadFileName);
    }
}
