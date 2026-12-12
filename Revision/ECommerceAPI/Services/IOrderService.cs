using ECommerceAPI.DTO;

namespace ECommerceAPI.Services;

public interface IOrderService
{
    Task<OrderOperationResult> CheckoutAsync(string email, CheckoutRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderResponse>> GetOrdersAsync(string email, bool isAdmin, CancellationToken cancellationToken);
    Task<OrderResponse?> GetOrderAsync(int orderId, string email, bool isAdmin, CancellationToken cancellationToken);
    Task<OrderOperationResult> CancelAsync(int orderId, string email, bool isAdmin, CancellationToken cancellationToken);
    Task<OrderOperationResult> UpdateStatusAsync(int orderId, string status, CancellationToken cancellationToken);
}
