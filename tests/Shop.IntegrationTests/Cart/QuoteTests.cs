using System.Net;
using System.Net.Http.Json;
using Shop.Api.Cart;
using Shop.Domain.Pricing;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Cart;

/// <summary>
/// The arithmetic is covered by unit tests. These check what only shows up when the pieces are
/// connected: validation, coupon lookup and prices coming from the database.
/// </summary>
public sealed class QuoteTests(ShopApi api)
{
    [Fact]
    public async Task Coupon_is_found_whatever_its_case()
    {
        var code = $"T{Guid.NewGuid():N}"[..20].ToUpperInvariant();
        await api.WithDbAsync(async db =>
        {
            db.Coupons.Add(new Coupon { Code = code, Kind = CouponKind.Percentage, Value = 10m });
            await db.SaveChangesAsync();
        });
        var product = await api.CreateProductAsync(price: 100.00m);
        using var client = api.CreateClient();

        var price = await client.QuoteAsync([new(product.Id, 1)], $" {code.ToLowerInvariant()} ");

        Assert.Equal((CouponStatus.Applied, 10.00m), (price.CouponStatus, price.Discount));
    }

    [Fact]
    public async Task Unknown_coupon_is_reported_and_the_cart_is_still_priced()
    {
        var product = await api.CreateProductAsync(price: 100.00m);
        using var client = api.CreateClient();

        var price = await client.QuoteAsync([new(product.Id, 1)], "NOSUCHCODE");

        Assert.Equal((CouponStatus.Unknown, 108.00m), (price.CouponStatus, price.Total));
    }

    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(1, HttpStatusCode.OK)]
    [InlineData(10, HttpStatusCode.OK)]
    [InlineData(11, HttpStatusCode.BadRequest)]
    public async Task Quantity_limits(int quantity, HttpStatusCode expected)
    {
        var product = await api.CreateProductAsync();

        var response = await PostAsync(new QuoteRequest([new(product.Id, quantity)], null));

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Listing_a_product_twice_cannot_get_around_the_quantity_limit()
    {
        var product = await api.CreateProductAsync();

        var response = await PostAsync(new QuoteRequest([new(product.Id, 10), new(product.Id, 10)], null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Empty_cart_is_rejected()
    {
        var response = await PostAsync(new QuoteRequest([], null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Product_that_no_longer_exists_is_reported()
    {
        var response = await PostAsync(new QuoteRequest([new(Guid.NewGuid(), 1)], null));

        await response.AssertProblemAsync(HttpStatusCode.NotFound, "product_not_found");
    }

    private async Task<HttpResponseMessage> PostAsync(QuoteRequest request)
    {
        using var client = api.CreateClient();
        return await client.PostAsJsonAsync("/api/cart/quote", request, TestContext.Current.CancellationToken);
    }
}
