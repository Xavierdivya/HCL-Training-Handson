using PharmacyOrdering.Api.Models;

namespace PharmacyOrdering.Api.Repositories.Interfaces;

public interface ICartRepository
{
    Task<Cart?> GetByUserIdAsync(string userId);
    Task<Cart> GetOrCreateByUserIdAsync(string userId);
    Task<CartItem?> GetItemByIdForUserAsync(int cartItemId, string userId);
    Task AddItemAsync(CartItem item);
    void RemoveItem(CartItem item);
    void ClearItems(Cart cart);
    Task SaveChangesAsync();
}
