using GreenGrid.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace GreenGrid.Infrastructure.Payments;

public class DummyPaymentGateway : IPaymentGateway
{
    private readonly ILogger<DummyPaymentGateway> _logger;

    public DummyPaymentGateway(ILogger<DummyPaymentGateway> logger)
    {
        _logger = logger;
    }

    public Task<GatewayChargeResult> ChargeAsync(
        string paymentReference,
        decimal amount,
        string currency,
        string paymentMethod,
        bool simulateFailure,
        CancellationToken cancellationToken = default)
    {
        if (simulateFailure)
        {
            _logger.LogWarning("Simulated payment failure for {PaymentReference} ({Amount} {Currency}).", paymentReference, amount, currency);
            return Task.FromResult(new GatewayChargeResult(false, null, "Simulated gateway decline requested."));
        }

        var txId = $"SIM-TXN-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        _logger.LogInformation("Simulated payment succeeded: {PaymentReference} -> {TransactionId} ({Amount} {Currency} via {Method}).",
            paymentReference, txId, amount, currency, paymentMethod);

        return Task.FromResult(new GatewayChargeResult(true, txId, null));
    }
}
