using System.Net;
using System.Net.Http.Json;
using Shop.Api.Catalog;
using Shop.Api.Orders;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Auth;

public sealed class AccessControlTests(ShopApi api)
{
    [Fact]
    public async Task Customers_cannot_read_each_others_orders()
    {
        var product = await api.CreateProductAsync();
        var alice = await api.CreateShopperAsync();
        var mallory = await api.CreateShopperAsync();
        var order = await (await alice.BuyAsync(product)).ReadAsync<OrderResponse>();

        var response = await mallory.GetAsync($"/api/orders/{order.Id}", TestContext.Current.CancellationToken);

        await response.AssertProblemAsync(HttpStatusCode.NotFound, "order_not_found");
    }

    [Theory]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("GET", "/api/orders/6f0b8a52-3f0e-4d4e-9b8f-0a1f5c1d2e3f")]
    [InlineData("POST", "/api/orders")]
    [InlineData("POST", "/api/admin/products")]
    [InlineData("PUT", "/api/admin/products/6f0b8a52-3f0e-4d4e-9b8f-0a1f5c1d2e3f")]
    public async Task Anonymous_visitors_get_401(string method, string path)
    {
        using var visitor = api.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method != "GET")
        {
            request.Content = JsonContent.Create(new { });
        }

        var response = await visitor.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Ordinary_customers_cannot_create_products()
    {
        var shopper = await api.CreateShopperAsync();

        var response = await shopper.PostAsJsonAsync(
            "/api/admin/products",
            new SaveProductRequest("Free stuff", "Test", 0m, 1),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
