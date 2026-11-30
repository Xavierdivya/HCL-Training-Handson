using PharmacyOrdering.Api.DTOs.Cart;

namespace PharmacyOrdering.Api.Services.Interfaces;

public interface ICartService
{
    Task<CartResponseDto> GetCartAsync(string userId);
    Task<CartResponseDto> AddItemAsync(string userId, AddCartItemRequestDto request);
    Task<CartResponseDto> UpdateItemQuantityAsync(string userId, int cartItemId, UpdateCartItemRequestDto request);
    Task<CartResponseDto> RemoveItemAsync(string userId, int cartItemId);
    Task ClearCartAsync(string userId);
}
