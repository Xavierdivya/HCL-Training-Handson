
using System.Text.Json;
using OrderService.API.Messaging.Events;
using RabbitMQ.Client;

namespace OrderService.API.Messaging;

public sealed class OrderMessagePublisher(
    RabbitMqConnection rabbitMqConnection)
{
    public async Task PublishOrderCreatedAsync(
        OrderCreated orderCreated,
        CancellationToken cancellationToken = default)
    {
        var connection =
            await rabbitMqConnection.GetConnectionAsync(cancellationToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        // Declare a fanout exchange
        await channel.ExchangeDeclareAsync(
            exchange: "order-events",
            type: ExchangeType.Fanout,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        // Serialize event into JSON
        var message = JsonSerializer.SerializeToUtf8Bytes(orderCreated);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        // Publish message
        await channel.BasicPublishAsync(
            exchange: "order-events",
            routingKey: string.Empty,
            mandatory: false,
            basicProperties: properties,
            body: message,
            cancellationToken: cancellationToken);
    }
}
