
using RabbitMQ.Client;

namespace InventoryService.API.Messaging;

public sealed class RabbitMqConnection : IAsyncDisposable
{
    private readonly IConfiguration _configuration;
    private IConnection? _connection;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public RabbitMqConnection(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<IConnection> GetConnectionAsync(
        CancellationToken cancellationToken = default)
    {
        if (_connection is { IsOpen: true })
            return _connection;

        await _lock.WaitAsync(cancellationToken);

        try
        {
            if (_connection is { IsOpen: true })
                return _connection;

            var uri = _configuration["MESSAGING_URI"];

            if (string.IsNullOrWhiteSpace(uri))
                throw new InvalidOperationException(
                    "RabbitMQ URI is not configured.");

            var factory = new ConnectionFactory
            {
                Uri = new Uri(uri),
                ClientProvidedName = "InventoryService"
            };

            _connection = await factory.CreateConnectionAsync(
                cancellationToken);

            return _connection;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();

        _lock.Dispose();
    }
}
