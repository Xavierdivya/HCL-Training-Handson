using PharmacyOrdering.Api.DTOs.Orders;
using PharmacyOrdering.Api.Enums;

namespace PharmacyOrdering.Api.Services.Interfaces;

public interface IOrderService
{
    Task<List<DeliveryAddressDto>> GetAddressesAsync(string userId);
    Task<DeliveryAddressDto> AddAddressAsync(string userId, CreateDeliveryAddressRequestDto request);
    Task<bool> DeleteAddressAsync(int addressId, string userId);

    Task<OrderResponseDto> PlaceOrderAsync(string userId, CreateOrderRequestDto request);
    Task<OrderResponseDto?> AttachPrescriptionAsync(int orderId, string userId, int prescriptionId);
    Task<List<OrderResponseDto>> GetMyOrdersAsync(string userId);
    Task<OrderResponseDto?> GetMyOrderByIdAsync(int orderId, string userId);
    Task<bool> CancelMyOrderAsync(int orderId, string userId);

    Task<List<OrderResponseDto>> GetAllOrdersAsync(OrderStatus? status = null);
    Task<OrderResponseDto?> GetOrderByIdAsync(int orderId);
    Task<List<OrderResponseDto>> GetOrdersAwaitingReviewAsync();
    Task<OrderResponseDto?> UpdateOrderStatusAsync(int orderId, OrderStatus newStatus, string performedByUserId, bool isPharmacistOnly);
}
