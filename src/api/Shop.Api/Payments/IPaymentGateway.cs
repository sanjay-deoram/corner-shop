namespace Shop.Api.Payments;

public sealed record ChargeRequest(Guid OrderId, decimal Amount, string PaymentToken);

public enum PaymentOutcome
{
    Approved,
    Declined,

    /// <summary>We do not know whether the customer was charged. This is not the same as declined.</summary>
    Unknown,
}

public sealed record PaymentResult(PaymentOutcome Outcome, string? Reference = null);

public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(ChargeRequest request, CancellationToken ct);
}
