using Microsoft.EntityFrameworkCore;
using PharmacyOrdering.Api.Data;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;

namespace PharmacyOrdering.Api.Repositories.Implementations;

public class CartRepository : ICartRepository
{
    private readonly ApplicationDbContext _db;

    public CartRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Cart?> GetByUserIdAsync(string userId)
    {
        return await _db.Carts
            .Include(c => c.Items)
                .ThenInclude(i => i.Medicine)
            .FirstOrDefaultAsync(c => c.UserId == userId);
    }

    public async Task<Cart> GetOrCreateByUserIdAsync(string userId)
    {
        var cart = await GetByUserIdAsync(userId);
        if (cart != null)
            return cart;

        cart = new Cart
        {
            UserId = userId,
            UpdatedAt = DateTime.UtcNow
        };
        await _db.Carts.AddAsync(cart);
        await _db.SaveChangesAsync();
        return cart;
    }

    public async Task<CartItem?> GetItemByIdForUserAsync(int cartItemId, string userId)
    {
        return await _db.CartItems
            .Include(i => i.Cart)
            .Include(i => i.Medicine)
            .FirstOrDefaultAsync(i => i.CartItemId == cartItemId && i.Cart.UserId == userId);
    }

    public async Task AddItemAsync(CartItem item)
    {
        await _db.CartItems.AddAsync(item);
    }

    public void RemoveItem(CartItem item)
    {
        _db.CartItems.Remove(item);
    }

    public void ClearItems(Cart cart)
    {
        _db.CartItems.RemoveRange(cart.Items);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }
}
