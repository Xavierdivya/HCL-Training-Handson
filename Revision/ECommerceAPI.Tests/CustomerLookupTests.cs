
using Moq;
using Xunit;

// Dependency contract
public interface ICustomerRepository
{
    Task<string?> GetEmailAsync(int id);
}

// Class we want to test
public class CustomerLookupService
{
    private readonly ICustomerRepository _repository;

    public CustomerLookupService(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<string> GetEmailAsync(int id)
    {
        var email = await _repository.GetEmailAsync(id);

        return email ?? "Customer not found";
    }
}

// Unit tests
public class CustomerLookupTests
{
    [Fact]
    public async Task GetEmailAsync_ReturnsCustomerEmail()
    {
        // Arrange
        var mockRepository = new Mock<ICustomerRepository>();

        mockRepository
            .Setup(repo => repo.GetEmailAsync(1))
            .ReturnsAsync("divya@gmail.com");

        var service = new CustomerLookupService(
            mockRepository.Object);

        // Act
        var result = await service.GetEmailAsync(1);

        // Assert
        Assert.Equal("divya@gmail.com", result);

        mockRepository.Verify(
            repo => repo.GetEmailAsync(1),
            Times.Once);
    }

    [Fact]
    public async Task GetEmailAsync_ReturnsNotFound_WhenEmailIsNull()
    {
        // Arrange
        var mockRepository = new Mock<ICustomerRepository>();

        mockRepository
            .Setup(repo => repo.GetEmailAsync(10))
            .ReturnsAsync((string?)null);

        var service = new CustomerLookupService(
            mockRepository.Object);

        // Act
        var result = await service.GetEmailAsync(10);

        // Assert
        Assert.Equal("Customer not found", result);
    }
}
