
using OrderService.API.DTOs;

namespace OrderService.API.Services;

public interface IOrderService
{
    IReadOnlyCollection<OrderResponse> GetAll();

    OrderResponse? GetById(int id);

    Task<OrderResponse> CreateAsync(CreateOrderRequest request);
    bool UpdateStatus(int id, UpdateOrderStatusRequest request);

    bool Delete(int id);
}
