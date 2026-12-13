
using ECommerceAPI.DTO;
using ECommerceAPI.Models;
using ECommerceAPI.Repositories;
using ECommerceAPI.Services;
using Moq;
using Xunit;

namespace ECommerceAPI.Tests
{
    public class ProductServiceTests
    {
        private readonly Mock<IProductRepository> _mockRepository;
        private readonly ProductService _service;

        public ProductServiceTests()
        {
            _mockRepository = new Mock<IProductRepository>();
            _service = new ProductService(_mockRepository.Object);
        }

        [Fact]
        public async Task CreateAsync_InvalidPrice_ThrowsException()
        {
            // Arrange
            var dto = new ProductCreateDto
            {
                ProductName = "Laptop",
                Price = 0,
                StockQuantity = 10,
                CategoryId = 1
            };

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(
                () => _service.CreateAsync(dto));
        }

        [Fact]
        public async Task CreateAsync_CategoryNotFound_ThrowsException()
        {
            // Arrange
            var dto = new ProductCreateDto
            {
                ProductName = "Laptop",
                Price = 50000,
                StockQuantity = 10,
                CategoryId = 100
            };

            _mockRepository
                .Setup(r => r.CategoryExistsAsync(100))
                .ReturnsAsync(false);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _service.CreateAsync(dto));
        }

        [Fact]
        public async Task CreateAsync_ValidProduct_ReturnsProduct()
        {
            // Arrange
            var dto = new ProductCreateDto
            {
                ProductName = "Monitor",
                Description = "Full HD Monitor",
                Price = 8500,
                StockQuantity = 15,
                CategoryId = 1
            };

            var savedProduct = new Product
            {
                ProductId = 10,
                ProductName = "Monitor",
                Description = "Full HD Monitor",
                Price = 8500,
                StockQuantity = 15,
                CategoryId = 1,
                IsActive = true,
                Category = new Category
                {
                    CategoryId = 1,
                    CategoryName = "Electronics"
                }
            };

            _mockRepository
                .Setup(r => r.CategoryExistsAsync(1))
                .ReturnsAsync(true);

            _mockRepository
                .Setup(r => r.CreateAsync(It.IsAny<Product>()))
                .ReturnsAsync((Product product) =>
                {
                    product.ProductId = 10;
                    return product;
                });

            _mockRepository
                .Setup(r => r.GetByIdAsync(10))
                .ReturnsAsync(savedProduct);

            // Act
            var result = await _service.CreateAsync(dto);

            // Assert
            Assert.Equal(10, result.ProductId);
            Assert.Equal("Monitor", result.ProductName);
            Assert.Equal("Electronics", result.CategoryName);
            Assert.Equal(8500, result.Price);
        }

        [Fact]
        public async Task UpdateAsync_ProductNotFound_ReturnsFalse()
        {
            // Arrange
            _mockRepository
                .Setup(r => r.CategoryExistsAsync(1))
                .ReturnsAsync(true);

            _mockRepository
                .Setup(r => r.GetByIdAsync(100))
                .ReturnsAsync((Product?)null);

            var dto = new ProductUpdateDto
            {
                ProductName = "Updated Product",
                Price = 5000,
                StockQuantity = 10,
                CategoryId = 1,
                IsActive = true
            };

            // Act
            var result = await _service.UpdateAsync(100, dto);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task UpdateAsync_StockChangeMustUseInventoryAdjustment()
        {
            _mockRepository.Setup(r => r.CategoryExistsAsync(1)).ReturnsAsync(true);
            _mockRepository.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(new Product
            {
                ProductId = 10, ProductName = "Phone", Price = 100, StockQuantity = 5,
                CategoryId = 1, IsActive = true
            });
            var dto = new ProductUpdateDto
            {
                ProductName = "Phone", Price = 100, StockQuantity = 8,
                CategoryId = 1, IsActive = true
            };

            await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateAsync(10, dto));
            _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Never);
        }

        [Fact]
        public async Task DeleteAsync_ProductNotFound_ReturnsFalse()
        {
            // Arrange
            _mockRepository
                .Setup(r => r.GetByIdAsync(100))
                .ReturnsAsync((Product?)null);

            // Act
            var result = await _service.DeleteAsync(100);

            // Assert
            Assert.False(result);
        }
    }
}
