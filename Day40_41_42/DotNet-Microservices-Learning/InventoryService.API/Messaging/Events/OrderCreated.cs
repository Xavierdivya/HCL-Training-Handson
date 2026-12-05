namespace InventoryService.API.Messaging.Events;

public record OrderCreated(
    int OrderId,
    int ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal TotalAmount,
    DateTime OrderDate
);