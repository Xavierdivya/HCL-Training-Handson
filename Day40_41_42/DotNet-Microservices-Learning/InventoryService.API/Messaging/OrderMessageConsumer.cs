
using System.Text.Json;
using InventoryService.API.Messaging.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace InventoryService.API.Messaging;

public sealed class OrderMessageConsumer(
    RabbitMqConnection rabbitMqConnection,
    ILogger<OrderMessageConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var connection =
            await rabbitMqConnection.GetConnectionAsync(stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        await channel.ExchangeDeclareAsync(
            exchange: "order-events",
            type: ExchangeType.Fanout,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: "inventory-queue",
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await channel.QueueBindAsync(
            queue: "inventory-queue",
            exchange: "order-events",
            routingKey: string.Empty,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var order = JsonSerializer.Deserialize<OrderCreated>(
                    eventArgs.Body.ToArray());

                if (order is null)
                    throw new InvalidOperationException(
                        "Received an empty order event.");

                logger.LogInformation(
                    "InventoryService received OrderCreated. " +
                    "OrderId: {OrderId}, Product: {ProductName}, Quantity: {Quantity}",
                    order.OrderId,
                    order.ProductName,
                    order.Quantity);

                

                await channel.BasicAckAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);
                
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to process order event.");

                await channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: "inventory-queue",
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "InventoryService is listening to inventory-queue.");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
