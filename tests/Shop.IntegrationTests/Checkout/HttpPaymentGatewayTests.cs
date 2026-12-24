using Microsoft.Extensions.Logging.Abstractions;
using Shop.Api.Payments;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Shop.IntegrationTests.Checkout;

/// <summary>
/// Tests our side of the payment provider's HTTP contract against a local server that can misbehave
/// on demand. The real provider's sandbox cannot be told to time out exactly when we need it to.
/// </summary>
public sealed class HttpPaymentGatewayTests : IDisposable
{
    private static readonly ChargeRequest Charge = new(Guid.NewGuid(), 64.80m, "tok_visa");

    private readonly WireMockServer _provider = WireMockServer.Start();
    private readonly HttpClient _http;
    private readonly HttpPaymentGateway _gateway;

    public HttpPaymentGatewayTests()
    {
        _http = new HttpClient { BaseAddress = new Uri(_provider.Url!), Timeout = TimeSpan.FromSeconds(30) };
        _gateway = new HttpPaymentGateway(_http, NullLogger<HttpPaymentGateway>.Instance);
    }

    [Fact]
    public async Task Approved_charge_returns_the_provider_reference()
    {
        ProviderAnswers(Response.Create().WithStatusCode(201).WithBodyAsJson(new { id = "ch_42" }));

        var result = await _gateway.ChargeAsync(Charge, TestContext.Current.CancellationToken);

        Assert.Equal(new PaymentResult(PaymentOutcome.Approved, "ch_42"), result);
    }

    [Fact]
    public async Task Sends_the_amount_and_uses_the_order_id_as_idempotency_key()
    {
        ProviderAnswers(Response.Create().WithStatusCode(201).WithBodyAsJson(new { id = "ch_42" }));

        await _gateway.ChargeAsync(Charge, TestContext.Current.CancellationToken);

        var sent = Assert.Single(_provider.LogEntries).RequestMessage!;
        Assert.Equal(Charge.OrderId.ToString(), Assert.Single(sent.Headers!["Idempotency-Key"]));
        Assert.Equal("""{"amount":64.80,"currency":"USD","token":"tok_visa"}""", sent.Body);
    }

    [Fact]
    public async Task Payment_required_means_declined()
    {
        ProviderAnswers(Response.Create().WithStatusCode(402));

        var result = await _gateway.ChargeAsync(Charge, TestContext.Current.CancellationToken);

        Assert.Equal(PaymentOutcome.Declined, result.Outcome);
    }

    [Fact]
    public async Task Server_error_means_we_do_not_know()
    {
        ProviderAnswers(Response.Create().WithStatusCode(500));

        var result = await _gateway.ChargeAsync(Charge, TestContext.Current.CancellationToken);

        Assert.Equal(PaymentOutcome.Unknown, result.Outcome);
    }

    [Fact]
    public async Task Timeout_means_we_do_not_know()
    {
        // Only this test gets a short timeout. Shared by all, it made the others fail on a busy machine.
        _http.Timeout = TimeSpan.FromMilliseconds(200);
        ProviderAnswers(Response.Create().WithStatusCode(201).WithDelay(TimeSpan.FromSeconds(5)));

        var result = await _gateway.ChargeAsync(Charge, TestContext.Current.CancellationToken);

        Assert.Equal(PaymentOutcome.Unknown, result.Outcome);
    }

    [Fact]
    public async Task Unreadable_success_means_we_do_not_know()
    {
        ProviderAnswers(Response.Create().WithStatusCode(200).WithBody("<html>maintenance</html>"));

        var result = await _gateway.ChargeAsync(Charge, TestContext.Current.CancellationToken);

        Assert.Equal(PaymentOutcome.Unknown, result.Outcome);
    }

    public void Dispose()
    {
        _http.Dispose();
        _provider.Dispose();
    }

    private void ProviderAnswers(IResponseBuilder response) =>
        _provider.Given(Request.Create().WithPath("/v1/charges").UsingPost()).RespondWith(response);
}
