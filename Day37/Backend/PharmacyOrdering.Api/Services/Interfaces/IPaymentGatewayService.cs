using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Models;

namespace PharmacyOrdering.Api.Services.Interfaces;

public record PaymentProcessResult(
    PaymentStatus Status,
    string ProviderName,
    string? TransactionReference,
    DateTime? PaidAt,
    string? FailureReason);

public interface IPaymentGatewayService
{
    Task<PaymentProcessResult> ProcessPaymentAsync(
        Order order,
        PaymentMethod method,
        bool simulateFailure = false);
}
