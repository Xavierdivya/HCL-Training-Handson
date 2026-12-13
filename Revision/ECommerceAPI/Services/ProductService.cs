
using ECommerceAPI.DTO;
using ECommerceAPI.Models;
using ECommerceAPI.Repositories;

namespace ECommerceAPI.Services
{
    public class ProductService : IProductService
    {
        private readonly IProductRepository _repository;

        public ProductService(IProductRepository repository)
        {
            _repository = repository;
        }

        public async Task<List<ProductResponseDto>> GetAllAsync()
        {
            var products = await _repository.GetAllAsync();
            return products.Select(MapToDto).ToList();
        }

        public async Task<ProductResponseDto?> GetByIdAsync(int id)
        {
            var product = await _repository.GetByIdAsync(id);
            return product == null ? null : MapToDto(product);
        }

        public async Task<ProductResponseDto> CreateAsync(ProductCreateDto dto)
        {
            if (dto.Price <= 0)
                throw new ArgumentException("Price must be greater than zero.");

            if (!await _repository.CategoryExistsAsync(dto.CategoryId))
                throw new KeyNotFoundException("Category not found.");

            var product = new Product
            {
                ProductName = dto.ProductName.Trim(),
                Description = dto.Description,
                Price = dto.Price,
                StockQuantity = dto.StockQuantity,
                CategoryId = dto.CategoryId,
                IsActive = true
            };

            await _repository.CreateAsync(product);

            var savedProduct = await _repository.GetByIdAsync(product.ProductId);
            return MapToDto(savedProduct!);
        }

        public async Task<bool> UpdateAsync(int id, ProductUpdateDto dto)
        {
            if (dto.Price <= 0)
                throw new ArgumentException("Price must be greater than zero.");

            if (!await _repository.CategoryExistsAsync(dto.CategoryId))
                throw new KeyNotFoundException("Category not found.");

            var product = await _repository.GetByIdAsync(id);
            if (product == null) return false;

            if (dto.StockQuantity != product.StockQuantity)
                throw new ArgumentException("Use the inventory adjustment endpoint to change stock.");

            product.ProductName = dto.ProductName.Trim();
            product.Description = dto.Description;
            product.Price = dto.Price;
            product.CategoryId = dto.CategoryId;
            product.IsActive = dto.IsActive;

            await _repository.UpdateAsync(product);
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var product = await _repository.GetByIdAsync(id);
            if (product == null) return false;

            await _repository.DeleteAsync(product);
            return true;
        }

        private static ProductResponseDto MapToDto(Product p)
        {
            return new ProductResponseDto
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                Description = p.Description,
                Price = p.Price,
                StockQuantity = p.StockQuantity,
                IsActive = p.IsActive,
                CategoryId = p.CategoryId,
                CategoryName = p.Category?.CategoryName ?? string.Empty
            };
        }
    }
}
