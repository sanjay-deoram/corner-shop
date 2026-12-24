using System.Collections.Concurrent;
using Shop.Api.Payments;

namespace Shop.IntegrationTests.Infrastructure;

/// <summary>Behaves like the sandbox provider and remembers every charge, so tests can count them.</summary>
public sealed class FakePaymentGateway : IPaymentGateway
{
    private readonly SandboxPaymentGateway _sandbox = new();
    private readonly ConcurrentQueue<ChargeRequest> _charges = new();

    public Task<PaymentResult> ChargeAsync(ChargeRequest request, CancellationToken ct)
    {
        _charges.Enqueue(request);
        return _sandbox.ChargeAsync(request, ct);
    }

    public IReadOnlyList<ChargeRequest> ChargesFor(Guid orderId) => [.. _charges.Where(c => c.OrderId == orderId)];
}
