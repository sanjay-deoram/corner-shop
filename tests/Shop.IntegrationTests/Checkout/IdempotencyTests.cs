using System.Net;
using System.Net.Http.Json;
using Shop.Api.Cart;
using Shop.Api.Orders;
using Shop.Api.Payments;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Checkout;

/// <summary>
/// Double-clicks, browser retries and flaky Wi-Fi all send the same checkout more than once.
/// However many times it arrives, the customer must get one order and pay once.
/// </summary>
public sealed class IdempotencyTests(ShopApi api)
{
    [Fact]
    public async Task Sending_the_same_checkout_twice_charges_once()
    {
        var product = await api.CreateProductAsync(stock: 5);
        var shopper = await api.CreateShopperAsync();
        var key = HttpExtensions.NewKey();

        var first = await (await shopper.BuyAsync(product, key: key)).ReadAsync<OrderResponse>();
        var second = await (await shopper.BuyAsync(product, key: key)).ReadAsync<OrderResponse>();

        Assert.Equal(first.Id, second.Id);
        Assert.Single(api.Payments.ChargesFor(first.Id));
        Assert.Equal(4, await api.StockOfAsync(product));
    }

    [Fact]
    public async Task Simultaneous_copies_of_the_last_item_all_get_the_same_order()
    {
        // Stock of 1 is what makes this hard: a careless implementation tells the second copy
        // "out of stock" because the first copy took the item for the very same order.
        var product = await api.CreateProductAsync(stock: 1);
        var shopper = await api.CreateShopperAsync();
        var key = HttpExtensions.NewKey();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => shopper.BuyAsync(product, key: key)));

        var orders = await Task.WhenAll(responses.Select(r => r.ReadAsync<OrderResponse>()));
        var orderId = Assert.Single(orders.Select(o => o.Id).Distinct());
        Assert.Single(api.Payments.ChargesFor(orderId));
        Assert.Equal(0, await api.StockOfAsync(product));
    }

    [Fact]
    public async Task Reusing_a_key_for_a_different_cart_is_an_error()
    {
        var product = await api.CreateProductAsync(stock: 5);
        var shopper = await api.CreateShopperAsync();
        var key = HttpExtensions.NewKey();
        await (await shopper.BuyAsync(product, quantity: 1, key: key)).ReadAsync<OrderResponse>();

        var response = await shopper.BuyAsync(product, quantity: 2, key: key);

        await response.AssertProblemAsync(HttpStatusCode.UnprocessableEntity, "idempotency_key_reused");
        Assert.Equal(4, await api.StockOfAsync(product));
    }

    [Fact]
    public async Task Replaying_a_declined_checkout_stays_declined_and_returns_stock_only_once()
    {
        var product = await api.CreateProductAsync(stock: 5);
        var shopper = await api.CreateShopperAsync();
        var key = HttpExtensions.NewKey();

        await shopper.BuyAsync(product, token: SandboxPaymentGateway.DeclinedToken, key: key);
        var replay = await shopper.BuyAsync(product, token: SandboxPaymentGateway.DeclinedToken, key: key);

        await replay.AssertProblemAsync(HttpStatusCode.PaymentRequired, "payment_declined");
        Assert.Equal(5, await api.StockOfAsync(product));
    }

    [Fact]
    public async Task Two_customers_can_use_the_same_key()
    {
        var product = await api.CreateProductAsync(stock: 5);
        var key = HttpExtensions.NewKey();
        var alice = await api.CreateShopperAsync();
        var bob = await api.CreateShopperAsync();

        var aliceOrder = await (await alice.BuyAsync(product, key: key)).ReadAsync<OrderResponse>();
        var bobOrder = await (await bob.BuyAsync(product, key: key)).ReadAsync<OrderResponse>();

        Assert.NotEqual(aliceOrder.Id, bobOrder.Id);
    }

    [Fact]
    public async Task Checkout_without_a_key_is_rejected()
    {
        var product = await api.CreateProductAsync();
        var shopper = await api.CreateShopperAsync();
        var request = new CheckoutRequest([new CartItem(product.Id, 1)], null, 16.79m, "tok_visa");

        var response = await shopper.PostAsJsonAsync("/api/orders", request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await api.OrdersContainingAsync(product));
    }
}
