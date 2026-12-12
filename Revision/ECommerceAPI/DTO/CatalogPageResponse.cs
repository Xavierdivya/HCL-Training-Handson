namespace ECommerceAPI.DTO;

public sealed class CatalogPageResponse
{
    public IReadOnlyList<ProductResponseDto> Items { get; init; } = Array.Empty<ProductResponseDto>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
}
