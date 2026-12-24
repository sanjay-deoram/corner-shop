using System.Net;

namespace Shop.Api.Payments;

/// <summary>Talks to the real payment provider over HTTP.</summary>
public sealed partial class HttpPaymentGateway(HttpClient http, ILogger<HttpPaymentGateway> logger) : IPaymentGateway
{
    public async Task<PaymentResult> ChargeAsync(ChargeRequest request, CancellationToken ct)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "v1/charges")
        {
            Content = JsonContent.Create(new { amount = request.Amount, currency = "USD", token = request.PaymentToken }),
        };
        // The order id doubles as the provider's idempotency key, so a retry can never charge twice.
        message.Headers.Add("Idempotency-Key", request.OrderId.ToString());

        try
        {
            using var response = await http.SendAsync(message, ct);
            if (response.StatusCode == HttpStatusCode.PaymentRequired)
            {
                return new PaymentResult(PaymentOutcome.Declined);
            }

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<ChargeResponse>(ct);
                return new PaymentResult(PaymentOutcome.Approved, body!.Id);
            }

            LogUnexpectedStatus(logger, (int)response.StatusCode, request.OrderId);
            return new PaymentResult(PaymentOutcome.Unknown);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            // Timeout, dropped connection or unreadable reply: the charge may still have gone through.
            LogNoAnswer(logger, e, request.OrderId);
            return new PaymentResult(PaymentOutcome.Unknown);
        }
    }

    [LoggerMessage(LogLevel.Error, "Payment provider returned {Status} for order {OrderId}")]
    private static partial void LogUnexpectedStatus(ILogger logger, int status, Guid orderId);

    [LoggerMessage(LogLevel.Error, "No usable answer from payment provider for order {OrderId}")]
    private static partial void LogNoAnswer(ILogger logger, Exception exception, Guid orderId);

    private sealed record ChargeResponse(string Id);
}
