
using ECommerceAPI.DTO;
using ECommerceAPI.Models;
using ECommerceAPI.Repositories;
using ECommerceAPI.Services;
using Moq;
using Xunit;

namespace ECommerceAPI.Tests
{
    public class CategoryServiceTests
    {
        private readonly Mock<ICategoryRepository> _mockRepository;
        private readonly CategoryService _service;

        public CategoryServiceTests()
        {
            _mockRepository = new Mock<ICategoryRepository>();
            _service = new CategoryService(_mockRepository.Object);
        }

        [Fact]
        public async Task GetAllAsync_ReturnsAllCategories()
        {
            // Arrange
            var categories = new List<Category>
            {
                new Category
                {
                    CategoryId = 1,
                    CategoryName = "Electronics",
                    Description = "Electronic products",
                    IsActive = true
                }
            };

            _mockRepository
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(categories);

            // Act
            var result = await _service.GetAllAsync();

            // Assert
            Assert.Single(result);
            Assert.Equal("Electronics", result[0].CategoryName);
        }

        [Fact]
        public async Task CreateAsync_DuplicateCategory_ThrowsException()
        {
            // Arrange
            var dto = new CategoryCreateDto
            {
                CategoryName = "Electronics",
                Description = "Electronic products"
            };

            _mockRepository
                .Setup(r => r.ExistsByNameAsync("Electronics", null))
                .ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.CreateAsync(dto));
        }

        [Fact]
        public async Task CreateAsync_ValidCategory_ReturnsCategory()
        {
            // Arrange
            var dto = new CategoryCreateDto
            {
                CategoryName = "Furniture",
                Description = "Home furniture"
            };

            _mockRepository
                .Setup(r => r.ExistsByNameAsync("Furniture", null))
                .ReturnsAsync(false);

            _mockRepository
                .Setup(r => r.CreateAsync(It.IsAny<Category>()))
                .ReturnsAsync((Category category) =>
                {
                    category.CategoryId = 4;
                    return category;
                });

            // Act
            var result = await _service.CreateAsync(dto);

            // Assert
            Assert.Equal(4, result.CategoryId);
            Assert.Equal("Furniture", result.CategoryName);
            _mockRepository.Verify(
                r => r.CreateAsync(It.IsAny<Category>()),
                Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_CategoryNotFound_ReturnsFalse()
        {
            // Arrange
            _mockRepository
                .Setup(r => r.GetByIdAsync(100))
                .ReturnsAsync((Category?)null);

            var dto = new CategoryUpdateDto
            {
                CategoryName = "Updated Category",
                Description = "Updated description",
                IsActive = true
            };

            // Act
            var result = await _service.UpdateAsync(100, dto);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task DeleteAsync_CategoryNotFound_ReturnsFalse()
        {
            // Arrange
            _mockRepository
                .Setup(r => r.GetByIdAsync(100))
                .ReturnsAsync((Category?)null);

            // Act
            var result = await _service.DeleteAsync(100);

            // Assert
            Assert.False(result);
        }
    }
}
