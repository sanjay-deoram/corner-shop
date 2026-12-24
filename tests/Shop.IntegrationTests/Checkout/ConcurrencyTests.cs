using System.Net;
using Shop.Api.Cart;
using Shop.Api.Orders;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Checkout;

/// <summary>These rules cannot be tested without a real database: row locks are what makes them true.</summary>
public sealed class ConcurrencyTests(ShopApi api)
{
    [Fact]
    public async Task Twenty_customers_cannot_buy_five_items()
    {
        var product = await api.CreateProductAsync(stock: 5);
        var shoppers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => api.CreateShopperAsync()));

        var responses = await Task.WhenAll(shoppers.Select(shopper => shopper.BuyAsync(product)));

        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(15, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, await api.StockOfAsync(product));
    }

    [Fact]
    public async Task Carts_with_the_same_items_in_opposite_order_do_not_deadlock()
    {
        var a = await api.CreateProductAsync(stock: 100);
        var b = await api.CreateProductAsync(stock: 100);
        var shoppers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => api.CreateShopperAsync()));
        var quote = await shoppers[0].QuoteAsync([new(a.Id, 1), new(b.Id, 1)]);

        var responses = await Task.WhenAll(shoppers.Select((shopper, i) =>
        {
            CartItem[] items = i % 2 == 0 ? [new(a.Id, 1), new(b.Id, 1)] : [new(b.Id, 1), new(a.Id, 1)];
            return shopper.CheckoutAsync(new CheckoutRequest(items, null, quote.Total, "tok_visa"));
        }));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(80, await api.StockOfAsync(a));
        Assert.Equal(80, await api.StockOfAsync(b));
    }
}
