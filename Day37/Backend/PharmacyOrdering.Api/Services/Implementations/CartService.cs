using PharmacyOrdering.Api.DTOs.Cart;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Services.Implementations;

public class CartService : ICartService
{
    private readonly ICartRepository _cartRepository;
    private readonly IMedicineRepository _medicineRepository;

    public CartService(
        ICartRepository cartRepository,
        IMedicineRepository medicineRepository)
    {
        _cartRepository = cartRepository;
        _medicineRepository = medicineRepository;
    }

    public async Task<CartResponseDto> GetCartAsync(string userId)
    {
        var cart = await _cartRepository.GetOrCreateByUserIdAsync(userId);
        return await BuildCartResponseAsync(cart);
    }

    public async Task<CartResponseDto> AddItemAsync(string userId, AddCartItemRequestDto request)
    {
        var medicine = await _medicineRepository.GetByIdAsync(request.MedicineId, includeInactive: false);
        if (medicine == null)
            throw new KeyNotFoundException("Medicine is not available.");

        if (medicine.RequiresSpecialAuthorization)
            throw new InvalidOperationException("This medicine requires special regulatory authorization and cannot be ordered via self-service cart.");

        var availableStock = await _medicineRepository.GetAvailableStockAsync(medicine.MedicineId);
        if (availableStock <= 0)
            throw new InvalidOperationException($"'{medicine.Name}' is currently out of stock.");

        var cart = await _cartRepository.GetOrCreateByUserIdAsync(userId);
        var existingItem = cart.Items.FirstOrDefault(i => i.MedicineId == medicine.MedicineId);
        var targetQty = (existingItem?.Quantity ?? 0) + request.Quantity;

        if (targetQty > availableStock)
            throw new InvalidOperationException($"Only {availableStock} units of '{medicine.Name}' are available.");

        if (existingItem != null)
        {
            existingItem.Quantity = targetQty;
        }
        else
        {
            var newItem = new CartItem
            {
                CartId = cart.CartId,
                MedicineId = medicine.MedicineId,
                Quantity = request.Quantity,
                AddedAt = DateTime.UtcNow
            };
            await _cartRepository.AddItemAsync(newItem);
            cart.Items.Add(newItem);
            newItem.Medicine = medicine;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _cartRepository.SaveChangesAsync();

        var reloaded = await _cartRepository.GetByUserIdAsync(userId) ?? cart;
        return await BuildCartResponseAsync(reloaded);
    }

    public async Task<CartResponseDto> UpdateItemQuantityAsync(string userId, int cartItemId, UpdateCartItemRequestDto request)
    {
        var item = await _cartRepository.GetItemByIdForUserAsync(cartItemId, userId);
        if (item == null)
            throw new KeyNotFoundException("Cart item not found.");

        if (!item.Medicine.IsActive || item.Medicine.RequiresSpecialAuthorization)
            throw new InvalidOperationException("This medicine is no longer eligible for self-service ordering.");

        var availableStock = await _medicineRepository.GetAvailableStockAsync(item.MedicineId);
        if (request.Quantity > availableStock)
            throw new InvalidOperationException($"Only {availableStock} units of '{item.Medicine.Name}' are available.");

        item.Quantity = request.Quantity;
        item.Cart.UpdatedAt = DateTime.UtcNow;
        await _cartRepository.SaveChangesAsync();

        var cart = await _cartRepository.GetByUserIdAsync(userId)!;
        return await BuildCartResponseAsync(cart!);
    }

    public async Task<CartResponseDto> RemoveItemAsync(string userId, int cartItemId)
    {
        var item = await _cartRepository.GetItemByIdForUserAsync(cartItemId, userId);
        if (item == null)
            throw new KeyNotFoundException("Cart item not found.");

        var cart = item.Cart;
        _cartRepository.RemoveItem(item);
        cart.UpdatedAt = DateTime.UtcNow;
        await _cartRepository.SaveChangesAsync();

        var reloaded = await _cartRepository.GetOrCreateByUserIdAsync(userId);
        return await BuildCartResponseAsync(reloaded);
    }

    public async Task ClearCartAsync(string userId)
    {
        var cart = await _cartRepository.GetByUserIdAsync(userId);
        if (cart == null || cart.Items.Count == 0)
            return;

        _cartRepository.ClearItems(cart);
        cart.UpdatedAt = DateTime.UtcNow;
        await _cartRepository.SaveChangesAsync();
    }

    private async Task<CartResponseDto> BuildCartResponseAsync(Cart cart)
    {
        var medIds = cart.Items.Select(i => i.MedicineId).ToList();
        var stockByMed = await _medicineRepository.GetAvailableStockByMedicineIdsAsync(medIds);

        var items = cart.Items.Select(i =>
        {
            var available = stockByMed.GetValueOrDefault(i.MedicineId, 0);
            var lineTotal = i.Medicine.Price * i.Quantity;
            return new CartItemResponseDto
            {
                CartItemId = i.CartItemId,
                MedicineId = i.MedicineId,
                MedicineName = i.Medicine.Name,
                BrandName = i.Medicine.BrandName,
                GenericName = i.Medicine.GenericName,
                ImageUrl = i.Medicine.ImageUrl,
                UnitPrice = i.Medicine.Price,
                Quantity = i.Quantity,
                LineTotal = lineTotal,
                AvailableStock = available,
                IsPrescriptionRequired = i.Medicine.IsPrescriptionRequired,
                RequiresSpecialAuthorization = i.Medicine.RequiresSpecialAuthorization
            };
        }).ToList();

        var subtotal = items.Sum(i => i.LineTotal);

        return new CartResponseDto
        {
            CartId = cart.CartId,
            Items = items,
            TotalItems = items.Sum(i => i.Quantity),
            Subtotal = subtotal,
            Total = subtotal,
            RequiresPrescription = items.Any(i => i.IsPrescriptionRequired)
        };
    }
}
