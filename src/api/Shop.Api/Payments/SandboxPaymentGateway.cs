namespace Shop.Api.Payments;

/// <summary>
/// Stands in for the payment provider in development and test environments. The token decides the
/// outcome, the same way real providers publish test card numbers.
/// </summary>
public sealed class SandboxPaymentGateway : IPaymentGateway
{
    public const string DeclinedToken = "tok_declined";
    public const string TimeoutToken = "tok_timeout";

    public Task<PaymentResult> ChargeAsync(ChargeRequest request, CancellationToken ct) =>
        Task.FromResult(request.PaymentToken switch
        {
            DeclinedToken => new PaymentResult(PaymentOutcome.Declined),
            TimeoutToken => new PaymentResult(PaymentOutcome.Unknown),
            _ => new PaymentResult(PaymentOutcome.Approved, $"sandbox_{request.OrderId:N}"),
        });
}
