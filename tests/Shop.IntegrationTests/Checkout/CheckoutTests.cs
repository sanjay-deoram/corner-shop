using System.Net;
using Shop.Api.Cart;
using Shop.Api.Orders;
using Shop.Api.Payments;
using Shop.Domain.Catalog;
using Shop.Domain.Orders;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Checkout;

public sealed class CheckoutTests(ShopApi api)
{
    [Fact]
    public async Task Paying_creates_a_paid_order_and_takes_the_items_out_of_stock()
    {
        var product = await api.CreateProductAsync(price: 30.00m, stock: 5);
        var shopper = await api.CreateShopperAsync();

        var response = await shopper.BuyAsync(product, quantity: 2);

        var order = await response.ReadAsync<OrderResponse>();
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(64.80m, order.Total); // 60.00 + free shipping + 4.80 tax
        Assert.Equal(3, await api.StockOfAsync(product));
        Assert.Equal(64.80m, Assert.Single(api.Payments.ChargesFor(order.Id)).Amount);
    }

    [Fact]
    public async Task Declined_payment_puts_the_items_back_in_stock()
    {
        var product = await api.CreateProductAsync(stock: 5);
        var shopper = await api.CreateShopperAsync();

        var response = await shopper.BuyAsync(product, quantity: 2, token: SandboxPaymentGateway.DeclinedToken);

        await response.AssertProblemAsync(HttpStatusCode.PaymentRequired, "payment_declined");
        Assert.Equal(5, await api.StockOfAsync(product));
    }

    [Fact]
    public async Task Payment_timeout_keeps_the_stock_and_puts_the_order_in_review()
    {
        var product = await api.CreateProductAsync(stock: 5);
        var shopper = await api.CreateShopperAsync();

        var response = await shopper.BuyAsync(product, quantity: 2, token: SandboxPaymentGateway.TimeoutToken);

        var order = await response.ReadAsync<OrderResponse>();
        Assert.Equal(OrderStatus.PaymentInReview, order.Status);
        Assert.Equal(3, await api.StockOfAsync(product)); // the customer may have paid for them
    }

    [Fact]
    public async Task Price_change_since_the_quote_stops_the_checkout()
    {
        var product = await api.CreateProductAsync(price: 20.00m, stock: 5);
        var shopper = await api.CreateShopperAsync();
        List<CartItem> items = [new(product.Id, 1)];
        var quote = await shopper.QuoteAsync(items);
        await SetPriceAsync(product, 25.00m);

        var response = await shopper.CheckoutAsync(new CheckoutRequest(items, null, quote.Total, "tok_visa"));

        await response.AssertProblemAsync(HttpStatusCode.Conflict, "price_changed");
        Assert.Equal(5, await api.StockOfAsync(product));
        Assert.Empty(await api.OrdersContainingAsync(product));
    }

    [Fact]
    public async Task When_one_item_is_sold_out_nothing_in_the_cart_is_reserved()
    {
        // Rows are reserved in id order, so the lower id guarantees "available" is taken before the failure.
        var available = await api.CreateProductAsync(stock: 5, id: Guid.Parse($"00000000-{Guid.NewGuid().ToString()[9..]}"));
        var soldOut = await api.CreateProductAsync(stock: 0);
        var shopper = await api.CreateShopperAsync();
        List<CartItem> items = [new(available.Id, 1), new(soldOut.Id, 1)];
        var quote = await shopper.QuoteAsync(items);

        var response = await shopper.CheckoutAsync(new CheckoutRequest(items, null, quote.Total, "tok_visa"));

        await response.AssertProblemAsync(HttpStatusCode.Conflict, "out_of_stock");
        Assert.Equal(5, await api.StockOfAsync(available));
        Assert.Empty(await api.OrdersContainingAsync(available));
    }

    [Fact]
    public async Task Order_keeps_the_price_the_customer_paid()
    {
        var product = await api.CreateProductAsync(price: 20.00m);
        var shopper = await api.CreateShopperAsync();
        var order = await (await shopper.BuyAsync(product)).ReadAsync<OrderResponse>();

        await SetPriceAsync(product, 99.00m);

        var reloaded = await (await shopper.GetAsync($"/api/orders/{order.Id}", TestContext.Current.CancellationToken))
            .ReadAsync<OrderResponse>();
        Assert.Equal(20.00m, Assert.Single(reloaded.Lines).UnitPrice);
        Assert.Equal(order.Total, reloaded.Total);
    }

    private Task SetPriceAsync(Product product, decimal price) => api.WithDbAsync(async db =>
    {
        (await db.Products.FindAsync(product.Id))!.Price = price;
        await db.SaveChangesAsync();
    });
}
