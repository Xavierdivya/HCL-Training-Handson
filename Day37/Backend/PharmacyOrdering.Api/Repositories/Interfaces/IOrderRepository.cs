using Microsoft.EntityFrameworkCore.Storage;
using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Models;

namespace PharmacyOrdering.Api.Repositories.Interfaces;

public interface IOrderRepository
{
    Task<IDbContextTransaction> BeginTransactionAsync();
    Task<List<DeliveryAddress>> GetAddressesByUserIdAsync(string userId);
    Task<DeliveryAddress?> GetAddressByIdForUserAsync(int addressId, string userId);
    Task AddAddressAsync(DeliveryAddress address);
    Task<List<Order>> GetByUserIdAsync(string userId);
    Task<Order?> GetByIdForUserAsync(int orderId, string userId);
    Task<List<Order>> GetAllAsync(OrderStatus? status = null);
    Task<Order?> GetByIdAsync(int orderId);
    Task<List<Order>> GetOrdersByPrescriptionIdAsync(int prescriptionId);
    Task<List<Order>> GetOrdersAwaitingPharmacistReviewAsync();
    Task AddOrderAsync(Order order);
    Task SaveChangesAsync();
}
