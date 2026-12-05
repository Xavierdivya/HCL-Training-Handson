using ProductService.API.DTOs;
using ProductService.API.Models;

namespace ProductService.API.Services;

public class ProductService : IProductService
{
    private readonly object _lock = new();
    private readonly List<Product> _products =
    [
        new Product
        {
            Id = 1,
            Name = "Wireless Headphones",
            Description = "Noise-cancelling over-ear headphones.",
            Price = 79.99m,
            IsActive = true
        },
        new Product
        {
            Id = 2,
            Name = "Mechanical Keyboard",
            Description = "Compact mechanical keyboard with RGB lighting.",
            Price = 99.50m,
            IsActive = true
        },
        new Product
        {
            Id = 3,
            Name = "USB-C Hub",
            Description = "Multi-port USB-C hub for laptops and tablets.",
            Price = 34.95m,
            IsActive = true
        }
    ];

    private int _nextId = 4;

    public IReadOnlyCollection<ProductResponse> GetAll()
    {
        lock (_lock)
        {
            return _products.Select(MapToResponse).ToList();
        }
    }

    public ProductResponse? GetById(int id)
    {
        lock (_lock)
        {
            var product = _products.FirstOrDefault(product => product.Id == id);
            return product is null ? null : MapToResponse(product);
        }
    }

    public ProductResponse Create(CreateProductRequest request)
    {
        lock (_lock)
        {
            var product = new Product
            {
                Id = _nextId++,
                Name = request.Name,
                Description = request.Description ?? string.Empty,
                Price = request.Price,
                IsActive = true
            };

            _products.Add(product);
            return MapToResponse(product);
        }
    }

    public bool Update(int id, UpdateProductRequest request)
    {
        lock (_lock)
        {
            var product = _products.FirstOrDefault(product => product.Id == id);
            if (product is null)
            {
                return false;
            }

            product.Name = request.Name;
            product.Description = request.Description ?? string.Empty;
            product.Price = request.Price;
            product.IsActive = request.IsActive;
            return true;
        }
    }

    public bool Delete(int id)
    {
        lock (_lock)
        {
            var product = _products.FirstOrDefault(product => product.Id == id);
            return product is not null && _products.Remove(product);
        }
    }

    private static ProductResponse MapToResponse(Product product)
    {
        return new ProductResponse
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            IsActive = product.IsActive
        };
    }
}
