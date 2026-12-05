
using OrderService.API.Clients;
using OrderService.API.DTOs;
using OrderService.API.Messaging;
using OrderService.API.Messaging.Events;
using OrderService.API.Models;

namespace OrderService.API.Services;

public class OrderService : IOrderService
{
    private readonly object _lock = new();

    private readonly OrderMessagePublisher _messagePublisher;

    private readonly List<Order> _orders = [];

    private readonly ProductServiceClient _productServiceClient;

    private int _nextId = 1;

    public OrderService(
    ProductServiceClient productServiceClient,
    OrderMessagePublisher messagePublisher)
    {
        _productServiceClient = productServiceClient;
        _messagePublisher = messagePublisher;
    }

    public IReadOnlyCollection<OrderResponse> GetAll()
    {
        lock (_lock)
        {
            return _orders.Select(MapToResponse).ToList();
        }
    }

    public OrderResponse? GetById(int id)
    {
        lock (_lock)
        {
            var order = _orders.FirstOrDefault(order => order.Id == id);

            return order is null ? null : MapToResponse(order);
        }
    }


    public async Task<OrderResponse> CreateAsync(CreateOrderRequest request)
    {
        // Step 1: Get product details from ProductService
        var product = await _productServiceClient.GetProductByIdAsync(
            request.ProductId);

        // Step 2: Validate product
        if (product is null)
        {
            throw new KeyNotFoundException(
                $"Product with ID {request.ProductId} was not found.");
        }

        if (!product.IsActive)
        {
            throw new InvalidOperationException(
                $"Product '{product.Name}' is currently inactive.");
        }

        // Step 3: Create and store order
        Order order;

        lock (_lock)
        {
            order = new Order
            {
                Id = _nextId++,
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = request.Quantity,
                TotalAmount = product.Price * request.Quantity,
                OrderDate = DateTime.UtcNow,
                Status = OrderStatus.Pending
            };

            _orders.Add(order);
        }

        // Step 4: Publish event outside the lock
        var orderCreated = new OrderCreated(
            order.Id,
            order.ProductId,
            order.ProductName,
            order.UnitPrice,
            order.Quantity,
            order.TotalAmount,
            order.OrderDate
        );

        await _messagePublisher.PublishOrderCreatedAsync(orderCreated);

        // Step 5: Return response
        return MapToResponse(order);
    }


    public bool UpdateStatus(int id, UpdateOrderStatusRequest request)
    {
        lock (_lock)
        {
            var order = _orders.FirstOrDefault(order => order.Id == id);

            if (order is null)
            {
                return false;
            }

            order.Status = request.Status;

            return true;
        }
    }

    public bool Delete(int id)
    {
        lock (_lock)
        {
            var order = _orders.FirstOrDefault(order => order.Id == id);

            return order is not null && _orders.Remove(order);
        }
    }

    private static OrderResponse MapToResponse(Order order)
    {
        return new OrderResponse
        {
            Id = order.Id,
            ProductId = order.ProductId,
            ProductName = order.ProductName,
            UnitPrice = order.UnitPrice,
            Quantity = order.Quantity,
            TotalAmount = order.TotalAmount,
            OrderDate = order.OrderDate,
            Status = order.Status
        };
    }
}
