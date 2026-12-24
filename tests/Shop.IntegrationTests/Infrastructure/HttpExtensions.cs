using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Shop.Api.Cart;
using Shop.Api.Orders;
using Shop.Domain.Catalog;
using Shop.Domain.Pricing;

namespace Shop.IntegrationTests.Infrastructure;

public static class HttpExtensions
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static async Task<PriceBreakdown> QuoteAsync(
        this HttpClient client, IReadOnlyList<CartItem> items, string? coupon = null)
    {
        var response = await client.PostAsJsonAsync(
            "/api/cart/quote", new QuoteRequest(items, coupon), TestContext.Current.CancellationToken);
        return await response.ReadAsync<PriceBreakdown>();
    }

    /// <summary>Quotes the cart, then buys it at the quoted price, the way the website does.</summary>
    public static async Task<HttpResponseMessage> BuyAsync(
        this HttpClient client, Product product, int quantity = 1, string token = "tok_visa", string? key = null)
    {
        List<CartItem> items = [new(product.Id, quantity)];
        var quote = await client.QuoteAsync(items);
        return await client.CheckoutAsync(new CheckoutRequest(items, null, quote.Total, token), key);
    }

    public static async Task<HttpResponseMessage> CheckoutAsync(
        this HttpClient client, CheckoutRequest request, string? key = null)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/orders") { Content = JsonContent.Create(request) };
        message.Headers.Add("Idempotency-Key", key ?? NewKey());
        return await client.SendAsync(message, TestContext.Current.CancellationToken);
    }

    public static string NewKey() => Guid.NewGuid().ToString();

    /// <summary>Reads a successful response. On failure, the assertion message includes what the API said.</summary>
    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode, $"Expected success but got {(int)response.StatusCode}: {body}");
        return JsonSerializer.Deserialize<T>(body, Json)!;
    }

    public static async Task AssertProblemAsync(this HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == status, $"Expected {(int)status} but got {(int)response.StatusCode}: {body}");
        using var problem = JsonDocument.Parse(body);
        Assert.Equal(code, problem.RootElement.GetProperty("code").GetString());
    }
}
