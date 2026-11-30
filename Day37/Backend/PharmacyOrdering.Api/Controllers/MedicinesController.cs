using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyOrdering.Api.DTOs.Medicines;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MedicinesController : ControllerBase
{
    private readonly IMedicineService _medicineService;

    public MedicinesController(IMedicineService medicineService)
    {
        _medicineService = medicineService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Search([FromQuery] MedicineSearchRequestDto request)
    {
        if (request.IncludeInactive && !User.IsInRole("Admin"))
            request.IncludeInactive = false;

        var result = await _medicineService.SearchAsync(request);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(int id)
    {
        var includeInactive = User.IsInRole("Admin");
        var result = await _medicineService.GetByIdAsync(id, includeInactive);
        if (result == null)
            return NotFound(new { message = "Medicine not found." });

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateMedicineRequestDto request)
    {
        var created = await _medicineService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.MedicineId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateMedicineRequestDto request)
    {
        var updated = await _medicineService.UpdateAsync(id, request);
        if (updated == null)
            return NotFound(new { message = "Medicine not found." });

        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _medicineService.DeleteOrDeactivateAsync(id);
        if (!deleted)
            return NotFound(new { message = "Medicine not found." });

        return NoContent();
    }

    [HttpPost("{id:int}/image")]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(4_000_000)]
    public async Task<IActionResult> UploadImage(int id, IFormFile file)
    {
        var imageUrl = await _medicineService.UploadImageAsync(id, file);
        if (imageUrl == null)
            return NotFound(new { message = "Medicine not found." });

        return Ok(new { imageUrl });
    }
}
