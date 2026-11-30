using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Services.Interfaces;

namespace PharmacyOrdering.Api.Services.Implementations;

/// <summary>
/// Development mock payment gateway provider. Never stores card numbers, CVVs, or credentials.
/// </summary>
public class MockPaymentGatewayService : IPaymentGatewayService
{
    private readonly IConfiguration _configuration;

    public MockPaymentGatewayService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<PaymentProcessResult> ProcessPaymentAsync(
        Order order,
        PaymentMethod method,
        bool simulateFailure = false)
    {
        if (method == PaymentMethod.CashOnDelivery)
        {
            var codEnabled = _configuration.GetValue<bool?>("PaymentSettings:EnableCashOnDelivery") ?? true;
            if (!codEnabled)
                throw new InvalidOperationException("Cash on Delivery is currently disabled.");

            return Task.FromResult(new PaymentProcessResult(
                Status: PaymentStatus.Pending,
                ProviderName: "CashOnDelivery",
                TransactionReference: $"COD-{order.OrderNumber}",
                PaidAt: null,
                FailureReason: null));
        }

        // Clearly labelled development mock card gateway
        if (simulateFailure)
        {
            return Task.FromResult(new PaymentProcessResult(
                Status: PaymentStatus.Failed,
                ProviderName: "DevelopmentMockPaymentGateway",
                TransactionReference: $"MOCK-FAIL-{Guid.NewGuid():N}"[..18].ToUpperInvariant(),
                PaidAt: null,
                FailureReason: "Simulated payment failure from development mock provider."));
        }

        return Task.FromResult(new PaymentProcessResult(
            Status: PaymentStatus.Paid,
            ProviderName: "DevelopmentMockPaymentGateway",
            TransactionReference: $"MOCK-PAY-{Guid.NewGuid():N}"[..18].ToUpperInvariant(),
            PaidAt: DateTime.UtcNow,
            FailureReason: null));
    }
}
