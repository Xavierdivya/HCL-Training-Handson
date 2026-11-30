using PharmacyOrdering.Api.DTOs.Orders;
using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Services.Implementations;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ICartRepository _cartRepository;
    private readonly IMedicineRepository _medicineRepository;
    private readonly IPrescriptionRepository _prescriptionRepository;
    private readonly IInventoryService _inventoryService;
    private readonly IPaymentGatewayService _paymentGatewayService;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IOrderRepository orderRepository,
        ICartRepository cartRepository,
        IMedicineRepository medicineRepository,
        IPrescriptionRepository prescriptionRepository,
        IInventoryService inventoryService,
        IPaymentGatewayService paymentGatewayService,
        ILogger<OrderService> logger)
    {
        _orderRepository = orderRepository;
        _cartRepository = cartRepository;
        _medicineRepository = medicineRepository;
        _prescriptionRepository = prescriptionRepository;
        _inventoryService = inventoryService;
        _paymentGatewayService = paymentGatewayService;
        _logger = logger;
    }

    public async Task<List<DeliveryAddressDto>> GetAddressesAsync(string userId)
    {
        var addresses = await _orderRepository.GetAddressesByUserIdAsync(userId);
        return addresses.Select(MapAddress).ToList();
    }

    public async Task<DeliveryAddressDto> AddAddressAsync(string userId, CreateDeliveryAddressRequestDto request)
    {
        var existing = await _orderRepository.GetAddressesByUserIdAsync(userId);
        if (request.IsDefault || existing.Count == 0)
        {
            foreach (var addr in existing)
                addr.IsDefault = false;
        }

        var address = new DeliveryAddress
        {
            UserId = userId,
            RecipientName = request.RecipientName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            AddressLine1 = request.AddressLine1.Trim(),
            AddressLine2 = string.IsNullOrWhiteSpace(request.AddressLine2) ? null : request.AddressLine2.Trim(),
            City = request.City.Trim(),
            State = request.State.Trim(),
            PostalCode = request.PostalCode.Trim(),
            Country = request.Country.Trim(),
            IsDefault = request.IsDefault || existing.Count == 0,
            CreatedAt = DateTime.UtcNow
        };

        await _orderRepository.AddAddressAsync(address);
        await _orderRepository.SaveChangesAsync();
        return MapAddress(address);
    }

    public async Task<bool> DeleteAddressAsync(int addressId, string userId)
    {
        var address = await _orderRepository.GetAddressByIdForUserAsync(addressId, userId);
        if (address == null)
            return false;

        address.IsDeleted = true;
        await _orderRepository.SaveChangesAsync();
        return true;
    }

    public async Task<OrderResponseDto> PlaceOrderAsync(string userId, CreateOrderRequestDto request)
    {
        var cart = await _cartRepository.GetByUserIdAsync(userId);
        if (cart == null || cart.Items.Count == 0)
            throw new ArgumentException("Your shopping cart is empty.");

        DeliveryAddress address;
        if (request.DeliveryAddressId.HasValue)
        {
            address = await _orderRepository.GetAddressByIdForUserAsync(request.DeliveryAddressId.Value, userId)
                ?? throw new KeyNotFoundException("Selected delivery address was not found.");
        }
        else if (request.NewDeliveryAddress != null)
        {
            var createdAddressDto = await AddAddressAsync(userId, request.NewDeliveryAddress);
            address = await _orderRepository.GetAddressByIdForUserAsync(createdAddressDto.DeliveryAddressId, userId)
                ?? throw new InvalidOperationException("Failed to load created delivery address.");
        }
        else
        {
            throw new ArgumentException("A delivery address is required to place an order.");
        }

        // Validate cart items and calculate totals solely from backend medicine prices
        var medIds = cart.Items.Select(i => i.MedicineId).ToList();
        var stockByMed = await _medicineRepository.GetAvailableStockByMedicineIdsAsync(medIds);

        var orderItems = new List<OrderItem>();
        decimal totalAmount = 0m;
        bool requiresPrescription = false;

        foreach (var cartItem in cart.Items)
        {
            var med = cartItem.Medicine;
            if (!med.IsActive)
                throw new InvalidOperationException($"'{med.Name}' is no longer available.");
            if (med.RequiresSpecialAuthorization)
                throw new InvalidOperationException($"'{med.Name}' requires special authorization and cannot be ordered online.");

            var available = stockByMed.GetValueOrDefault(med.MedicineId, 0);
            if (cartItem.Quantity > available)
                throw new InvalidOperationException($"Insufficient non-expired stock for '{med.Name}'. Available: {available}.");

            if (med.IsPrescriptionRequired)
                requiresPrescription = true;

            var subTotal = med.Price * cartItem.Quantity;
            totalAmount += subTotal;

            orderItems.Add(new OrderItem
            {
                MedicineId = med.MedicineId,
                Medicine = med,
                Quantity = cartItem.Quantity,
                UnitPrice = med.Price,
                SubTotal = subTotal,
                IsPrescriptionRequired = med.IsPrescriptionRequired
            });
        }

        Prescription? prescription = null;
        if (requiresPrescription)
        {
            if (!request.PrescriptionId.HasValue)
                throw new ArgumentException("One or more items require a prescription. Please upload or select a prescription.");

            prescription = await _prescriptionRepository.GetByIdForUserAsync(request.PrescriptionId.Value, userId)
                ?? throw new KeyNotFoundException("Selected prescription was not found for your account.");

            if (prescription.Status == PrescriptionStatus.Rejected)
                throw new InvalidOperationException("Cannot place an order using a rejected prescription. Please upload a valid prescription.");
        }

        await using var transaction = await _orderRepository.BeginTransactionAsync();

        var initialOrderStatus = requiresPrescription
            ? (prescription!.Status == PrescriptionStatus.Approved ? OrderStatus.Approved : OrderStatus.PrescriptionReviewPending)
            : OrderStatus.Pending;

        var addressSnapshot = string.Join(", ",
            new[] { address.AddressLine1, address.AddressLine2, address.City, address.State, address.PostalCode, address.Country }
                .Where(s => !string.IsNullOrWhiteSpace(s)));

        var order = new Order
        {
            OrderNumber = $"PO-{Guid.NewGuid():N}"[..13].ToUpperInvariant(),
            UserId = userId,
            DeliveryAddressId = address.DeliveryAddressId,
            DeliveryRecipient = address.RecipientName,
            DeliveryPhone = address.PhoneNumber,
            DeliveryAddressSnapshot = addressSnapshot,
            PrescriptionId = prescription?.PrescriptionId,
            RequiresPrescription = requiresPrescription,
            OrderDate = DateTime.UtcNow,
            TotalAmount = totalAmount,
            OrderStatus = initialOrderStatus,
            PaymentStatus = PaymentStatus.Pending,
            InventoryDeducted = false,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            UpdatedAt = DateTime.UtcNow,
            Items = orderItems
        };

        var paymentResult = await _paymentGatewayService.ProcessPaymentAsync(
            order,
            request.PaymentMethod,
            request.SimulatePaymentFailure);

        if (paymentResult.Status == PaymentStatus.Failed)
        {
            throw new InvalidOperationException(paymentResult.FailureReason ?? "Payment processing failed.");
        }

        order.PaymentStatus = paymentResult.Status;
        order.Payment = new Payment
        {
            PaymentMethod = request.PaymentMethod,
            PaymentStatus = paymentResult.Status,
            Amount = totalAmount,
            ProviderName = paymentResult.ProviderName,
            TransactionReference = paymentResult.TransactionReference,
            PaidAt = paymentResult.PaidAt,
            CreatedAt = DateTime.UtcNow
        };

        await _orderRepository.AddOrderAsync(order);
        await _orderRepository.SaveChangesAsync();

        // Deduct inventory immediately only when order does NOT await pharmacist review
        if (initialOrderStatus != OrderStatus.PrescriptionReviewPending)
        {
            await _inventoryService.DeductStockForOrderAsync(order, userId);
        }

        _cartRepository.ClearItems(cart);
        cart.UpdatedAt = DateTime.UtcNow;
        await _orderRepository.SaveChangesAsync();

        await transaction.CommitAsync();

        _logger.LogInformation("Order {OrderNumber} created with status {OrderStatus}", order.OrderNumber, order.OrderStatus);

        var created = await _orderRepository.GetByIdAsync(order.OrderId) ?? order;
        return MapOrder(created);
    }

    public async Task<OrderResponseDto?> AttachPrescriptionAsync(int orderId, string userId, int prescriptionId)
    {
        var order = await _orderRepository.GetByIdForUserAsync(orderId, userId);
        if (order == null)
            return null;

        if (!order.RequiresPrescription || order.OrderStatus != OrderStatus.PrescriptionReviewPending)
            throw new InvalidOperationException("Prescription can only be updated while the order is awaiting prescription review.");

        var prescription = await _prescriptionRepository.GetByIdForUserAsync(prescriptionId, userId)
            ?? throw new KeyNotFoundException("Prescription not found.");

        if (prescription.Status == PrescriptionStatus.Rejected)
            throw new InvalidOperationException("Cannot attach a rejected prescription.");

        await using var transaction = await _orderRepository.BeginTransactionAsync();

        order.PrescriptionId = prescription.PrescriptionId;
        order.UpdatedAt = DateTime.UtcNow;

        if (prescription.Status == PrescriptionStatus.Approved)
        {
            await _inventoryService.DeductStockForOrderAsync(order, userId);
            order.OrderStatus = OrderStatus.Approved;
        }

        await _orderRepository.SaveChangesAsync();
        await transaction.CommitAsync();

        var reloaded = await _orderRepository.GetByIdAsync(order.OrderId) ?? order;
        return MapOrder(reloaded);
    }

    public async Task<List<OrderResponseDto>> GetMyOrdersAsync(string userId)
    {
        var orders = await _orderRepository.GetByUserIdAsync(userId);
        return orders.Select(MapOrder).ToList();
    }

    public async Task<OrderResponseDto?> GetMyOrderByIdAsync(int orderId, string userId)
    {
        var order = await _orderRepository.GetByIdForUserAsync(orderId, userId);
        return order == null ? null : MapOrder(order);
    }

    public async Task<bool> CancelMyOrderAsync(int orderId, string userId)
    {
        await using var transaction = await _orderRepository.BeginTransactionAsync();

        var order = await _orderRepository.GetByIdForUserAsync(orderId, userId);
        if (order == null)
            return false;

        if (order.OrderStatus is not (OrderStatus.Pending or OrderStatus.PrescriptionReviewPending or OrderStatus.Approved))
            throw new InvalidOperationException($"Orders in status '{order.OrderStatus}' cannot be cancelled.");

        if (order.InventoryDeducted)
        {
            await _inventoryService.RestoreStockForOrderAsync(order, userId);
        }

        order.OrderStatus = OrderStatus.Cancelled;
        if (order.PaymentStatus == PaymentStatus.Paid)
        {
            order.PaymentStatus = PaymentStatus.Refunded;
            if (order.Payment != null)
                order.Payment.PaymentStatus = PaymentStatus.Refunded;
        }
        order.UpdatedAt = DateTime.UtcNow;

        await _orderRepository.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<List<OrderResponseDto>> GetAllOrdersAsync(OrderStatus? status = null)
    {
        var orders = await _orderRepository.GetAllAsync(status);
        return orders.Select(MapOrder).ToList();
    }

    public async Task<OrderResponseDto?> GetOrderByIdAsync(int orderId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);
        return order == null ? null : MapOrder(order);
    }

    public async Task<List<OrderResponseDto>> GetOrdersAwaitingReviewAsync()
    {
        var orders = await _orderRepository.GetOrdersAwaitingPharmacistReviewAsync();
        return orders.Select(MapOrder).ToList();
    }

    public async Task<OrderResponseDto?> UpdateOrderStatusAsync(
        int orderId,
        OrderStatus newStatus,
        string performedByUserId,
        bool isPharmacistOnly)
    {
        if (!Enum.IsDefined(typeof(OrderStatus), newStatus))
            throw new ArgumentException("Invalid order status.");

        if (isPharmacistOnly && newStatus is not (OrderStatus.Approved or OrderStatus.Processing or OrderStatus.Rejected or OrderStatus.Cancelled))
            throw new UnauthorizedAccessException("Pharmacists can only approve, process, reject, or cancel eligible orders.");

        await using var transaction = await _orderRepository.BeginTransactionAsync();

        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
            return null;

        if (order.OrderStatus is OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.Rejected)
            throw new InvalidOperationException($"Cannot transition an order that is already '{order.OrderStatus}'.");

        // Enforce critical prescription safety gate
        if (order.RequiresPrescription &&
            newStatus is OrderStatus.Approved or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered)
        {
            if (order.Prescription == null || order.Prescription.Status != PrescriptionStatus.Approved)
            {
                throw new InvalidOperationException(
                    "Order requires an approved prescription from an authorized pharmacist before it can proceed to fulfillment.");
            }
        }

        if (newStatus is OrderStatus.Approved or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered)
        {
            if (!order.InventoryDeducted)
            {
                await _inventoryService.DeductStockForOrderAsync(order, performedByUserId);
            }
        }
        else if (newStatus is OrderStatus.Cancelled or OrderStatus.Rejected)
        {
            if (order.InventoryDeducted)
            {
                await _inventoryService.RestoreStockForOrderAsync(order, performedByUserId);
            }

            if (order.PaymentStatus == PaymentStatus.Paid)
            {
                order.PaymentStatus = PaymentStatus.Refunded;
                if (order.Payment != null)
                    order.Payment.PaymentStatus = PaymentStatus.Refunded;
            }
        }

        if (newStatus == OrderStatus.Delivered && order.PaymentStatus == PaymentStatus.Pending)
        {
            order.PaymentStatus = PaymentStatus.Paid;
            if (order.Payment != null)
            {
                order.Payment.PaymentStatus = PaymentStatus.Paid;
                order.Payment.PaidAt = DateTime.UtcNow;
            }
        }

        order.OrderStatus = newStatus;
        order.UpdatedAt = DateTime.UtcNow;

        await _orderRepository.SaveChangesAsync();
        await transaction.CommitAsync();

        return MapOrder(order);
    }

    private static DeliveryAddressDto MapAddress(DeliveryAddress a) => new()
    {
        DeliveryAddressId = a.DeliveryAddressId,
        RecipientName = a.RecipientName,
        PhoneNumber = a.PhoneNumber,
        AddressLine1 = a.AddressLine1,
        AddressLine2 = a.AddressLine2,
        City = a.City,
        State = a.State,
        PostalCode = a.PostalCode,
        Country = a.Country,
        IsDefault = a.IsDefault
    };

    private static OrderResponseDto MapOrder(Order o) => new()
    {
        OrderId = o.OrderId,
        OrderNumber = o.OrderNumber,
        CustomerId = o.UserId,
        CustomerName = o.User?.FullName ?? string.Empty,
        CustomerEmail = o.User?.Email ?? string.Empty,
        OrderDate = o.OrderDate,
        TotalAmount = o.TotalAmount,
        OrderStatus = o.OrderStatus.ToString(),
        PaymentStatus = o.PaymentStatus.ToString(),
        RequiresPrescription = o.RequiresPrescription,
        PrescriptionId = o.PrescriptionId,
        PrescriptionReference = o.Prescription?.ReferenceNumber,
        PrescriptionStatus = o.Prescription?.Status.ToString(),
        DeliveryRecipient = o.DeliveryRecipient,
        DeliveryPhone = o.DeliveryPhone,
        DeliveryAddressSnapshot = o.DeliveryAddressSnapshot,
        Notes = o.Notes,
        Items = o.Items.Select(i => new OrderItemResponseDto
        {
            OrderItemId = i.OrderItemId,
            MedicineId = i.MedicineId,
            MedicineName = i.Medicine?.Name ?? string.Empty,
            BrandName = i.Medicine?.BrandName ?? string.Empty,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            SubTotal = i.SubTotal,
            IsPrescriptionRequired = i.IsPrescriptionRequired
        }).ToList(),
        Payment = o.Payment == null ? null : new PaymentResponseDto
        {
            PaymentId = o.Payment.PaymentId,
            PaymentMethod = o.Payment.PaymentMethod.ToString(),
            PaymentStatus = o.Payment.PaymentStatus.ToString(),
            Amount = o.Payment.Amount,
            TransactionReference = o.Payment.TransactionReference,
            ProviderName = o.Payment.ProviderName,
            PaidAt = o.Payment.PaidAt,
            FailureReason = o.Payment.FailureReason
        }
    };
}
