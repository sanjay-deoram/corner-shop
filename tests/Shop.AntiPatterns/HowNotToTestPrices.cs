using System.Reflection;
using Shop.Domain.Pricing;

namespace Shop.AntiPatterns;

/// <summary>
/// DO NOT COPY. Every test here is green, and every one stays green when bugs 01, 02 and 03 from
/// exercises/ are planted. The good versions are in tests/Shop.UnitTests/Pricing/PriceCalculatorTests.cs.
/// </summary>
public sealed class HowNotToTestPrices
{
    private readonly PriceCalculator _calculator = new(TimeProvider.System);

    // Problem: checks that the code ran, not that it was right. It raises coverage and catches nothing.
    [Fact]
    public void Test1()
    {
        var price = _calculator.Calculate([new CartLine(50m, 1)]);

        Assert.NotNull(price);
        Assert.True(price.Total > 0);
    }

    // Problem: 30 and 100 are far from the limit, so "more than 50" and "50 or more" look the same.
    // Better: 49.99, 50.00 and 50.01. See Ships_free_from_50_dollars.
    [Theory]
    [InlineData(30, false)]
    [InlineData(100, true)]
    public void Free_shipping_works(int subtotal, bool expectedFree)
    {
        var price = _calculator.Calculate([new CartLine(subtotal, 1)]);

        Assert.Equal(expectedFree, price.Shipping == 0);
    }

    // Problem: the expected value is calculated the way the code does it, so a mistake in one is
    // repeated in the other. Better: work the number out by hand and write it down.
    [Fact]
    public void Tax_is_correct()
    {
        const decimal unitPrice = 19.99m;

        var price = _calculator.Calculate([new CartLine(unitPrice, 3)]);

        Assert.Equal(Math.Round(unitPrice * 3 * PriceCalculator.TaxRate, 2), price.Tax);
    }

    // Problem: a time bomb. It uses the real clock, so it will fail on 1 January 2035 on every branch at
    // once, and it can never check the moment of expiry itself. Better: FakeTimeProvider.
    [Fact]
    public void Coupon_that_has_not_expired_works()
    {
        var coupon = new Coupon
        {
            Code = "X",
            Kind = CouponKind.Percentage,
            Value = 10m,
            ExpiresAt = new DateTimeOffset(2035, 1, 1, 0, 0, 0, TimeSpan.Zero),
        };

        Assert.Equal(10m, _calculator.Calculate([new CartLine(100m, 1)], coupon).Discount);
    }

    // Problem: tests a private detail. Renaming RoundToCents breaks this test although customers notice
    // nothing. Better: test rounding through the public result. See Half_a_cent_rounds_up.
    [Fact]
    public void RoundToCents_rounds()
    {
        var method = typeof(PriceCalculator).GetMethod("RoundToCents", BindingFlags.NonPublic | BindingFlags.Static)!;

        Assert.Equal(1.23m, method.Invoke(null, [1.234m]));
    }

    // Problem: passes whether or not Calculate throws. Better: Assert.Throws.
    [Fact]
    public void Empty_cart_is_handled()
    {
        try
        {
            _calculator.Calculate([]);
        }
        catch (ArgumentException)
        {
            // expected
        }
    }
}
