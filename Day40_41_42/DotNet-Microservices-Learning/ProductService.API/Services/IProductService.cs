using ProductService.API.DTOs;

namespace ProductService.API.Services;

public interface IProductService
{
    IReadOnlyCollection<ProductResponse> GetAll();

    ProductResponse? GetById(int id);

    ProductResponse Create(CreateProductRequest request);

    bool Update(int id, UpdateProductRequest request);

    bool Delete(int id);
}
