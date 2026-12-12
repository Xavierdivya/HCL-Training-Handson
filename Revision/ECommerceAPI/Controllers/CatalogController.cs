using ECommerceAPI.Data;
using ECommerceAPI.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerceAPI.Controllers;

[ApiController]
[Route("api/catalog")]
[Authorize(Roles = "Admin,Customer")]
public sealed class CatalogController : ControllerBase
{
    private readonly ECommerceDbContext _db;
    public CatalogController(ECommerceDbContext db) => _db = db;

    [HttpGet("products")]
    public async Task<ActionResult<CatalogPageResponse>> SearchProducts(
        [FromQuery] string? q,
        [FromQuery] int? categoryId,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string sort = "name",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100 ||
            minPrice < 0 || maxPrice < 0 ||
            (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice))
            return BadRequest(new { message = "Invalid search or pagination values." });

        var query = _db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Category != null && p.Category.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            query = query.Where(p => p.ProductName.ToLower().Contains(term) ||
                                     (p.Description != null && p.Description.ToLower().Contains(term)));
        }
        if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId.Value);
        if (minPrice.HasValue) query = query.Where(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue) query = query.Where(p => p.Price <= maxPrice.Value);

        query = sort.ToLowerInvariant() switch
        {
            "price" or "priceasc" => query.OrderBy(p => p.Price).ThenBy(p => p.ProductId),
            "pricedesc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.ProductId),
            "namedesc" => query.OrderByDescending(p => p.ProductName).ThenBy(p => p.ProductId),
            "name" or "nameasc" => query.OrderBy(p => p.ProductName).ThenBy(p => p.ProductId),
            _ => query.OrderBy(p => p.ProductName).ThenBy(p => p.ProductId)
        };

        var count = await query.CountAsync(cancellationToken);
        var products = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new ProductResponseDto
            {
                ProductId = p.ProductId, ProductName = p.ProductName,
                Description = p.Description, Price = p.Price,
                StockQuantity = p.StockQuantity, IsActive = p.IsActive,
                CategoryId = p.CategoryId, CategoryName = p.Category!.CategoryName
            }).ToListAsync(cancellationToken);

        return Ok(new CatalogPageResponse
        {
            Items = products, Page = page, PageSize = pageSize, TotalCount = count,
            TotalPages = (int)Math.Ceiling(count / (double)pageSize)
        });
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken) =>
        Ok(await _db.Categories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.CategoryName)
            .Select(c => new CategoryResponseDto
            {
                CategoryId = c.CategoryId, CategoryName = c.CategoryName,
                Description = c.Description, IsActive = c.IsActive
            }).ToListAsync(cancellationToken));
}
