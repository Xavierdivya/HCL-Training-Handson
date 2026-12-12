namespace ECommerceAPI.Services;

public interface IPaymentSimulator
{
    Task<bool> ProcessAsync(decimal amount, string method, CancellationToken cancellationToken);
}

/// <summary>Development payment adapter. It never contacts a payment provider.</summary>
public sealed class SimulatedPaymentProcessor : IPaymentSimulator
{
    public Task<bool> ProcessAsync(decimal amount, string method, CancellationToken cancellationToken) =>
        Task.FromResult(amount > 0 && method is "COD" or "NetBanking" or "Card" or "UPI");
}
