using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PharmacyOrdering.Api.Data;
using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;

namespace PharmacyOrdering.Api.Repositories.Implementations;

public class OrderRepository : IOrderRepository
{
    private readonly ApplicationDbContext _db;

    public OrderRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<IDbContextTransaction> BeginTransactionAsync()
    {
        return _db.Database.BeginTransactionAsync();
    }

    public async Task<List<DeliveryAddress>> GetAddressesByUserIdAsync(string userId)
    {
        return await _db.DeliveryAddresses
            .Where(a => a.UserId == userId && !a.IsDeleted)
            .OrderByDescending(a => a.IsDefault)
            .ThenByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<DeliveryAddress?> GetAddressByIdForUserAsync(int addressId, string userId)
    {
        return await _db.DeliveryAddresses
            .FirstOrDefaultAsync(a => a.DeliveryAddressId == addressId && a.UserId == userId && !a.IsDeleted);
    }

    public async Task AddAddressAsync(DeliveryAddress address)
    {
        await _db.DeliveryAddresses.AddAsync(address);
    }

    public async Task<List<Order>> GetByUserIdAsync(string userId)
    {
        return await _db.Orders
            .Include(o => o.User)
            .Include(o => o.Prescription)
            .Include(o => o.Payment)
            .Include(o => o.Items)
                .ThenInclude(i => i.Medicine)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
    }

    public async Task<Order?> GetByIdForUserAsync(int orderId, string userId)
    {
        return await _db.Orders
            .Include(o => o.User)
            .Include(o => o.Prescription)
            .Include(o => o.Payment)
            .Include(o => o.Items)
                .ThenInclude(i => i.Medicine)
            .FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId);
    }

    public async Task<List<Order>> GetAllAsync(OrderStatus? status = null)
    {
        var query = _db.Orders
            .Include(o => o.User)
            .Include(o => o.Prescription)
            .Include(o => o.Payment)
            .Include(o => o.Items)
                .ThenInclude(i => i.Medicine)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(o => o.OrderStatus == status.Value);
        }

        return await query
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
    }

    public async Task<Order?> GetByIdAsync(int orderId)
    {
        return await _db.Orders
            .Include(o => o.User)
            .Include(o => o.Prescription)
            .Include(o => o.Payment)
            .Include(o => o.Items)
                .ThenInclude(i => i.Medicine)
            .FirstOrDefaultAsync(o => o.OrderId == orderId);
    }

    public async Task<List<Order>> GetOrdersByPrescriptionIdAsync(int prescriptionId)
    {
        return await _db.Orders
            .Include(o => o.Items)
                .ThenInclude(i => i.Medicine)
            .Include(o => o.Payment)
            .Where(o => o.PrescriptionId == prescriptionId)
            .ToListAsync();
    }

    public async Task<List<Order>> GetOrdersAwaitingPharmacistReviewAsync()
    {
        return await _db.Orders
            .Include(o => o.User)
            .Include(o => o.Prescription)
            .Include(o => o.Payment)
            .Include(o => o.Items)
                .ThenInclude(i => i.Medicine)
            .Where(o => o.OrderStatus == OrderStatus.PrescriptionReviewPending)
            .OrderBy(o => o.OrderDate)
            .ToListAsync();
    }

    public async Task AddOrderAsync(Order order)
    {
        await _db.Orders.AddAsync(order);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }
}
