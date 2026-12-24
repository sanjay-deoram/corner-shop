using Microsoft.Extensions.Time.Testing;
using Shop.Domain.Pricing;

namespace Shop.UnitTests.Pricing;

public sealed class PriceCalculatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly PriceCalculator _calculator = new(new FakeTimeProvider(Now));

    [Fact]
    public void Adds_shipping_and_tax_to_the_subtotal()
    {
        var price = _calculator.Calculate([new CartLine(10.00m, 2), new CartLine(5.00m, 1)]);

        // Expected numbers are worked out by hand: 25.00 + 5.99 shipping + 2.00 tax (8% of 25.00).
        Assert.Equal(new PriceBreakdown(25.00m, 0m, 5.99m, 2.00m, 32.99m, CouponStatus.NotProvided), price);
    }

    [Theory]
    [InlineData("49.99", "5.99")] // one cent below the limit
    [InlineData("50.00", "0")] //    exactly on it
    [InlineData("50.01", "0")] //    one cent above
    public void Ships_free_from_50_dollars(string subtotal, string expectedShipping)
    {
        var price = _calculator.Calculate(CartWorth(subtotal));

        Assert.Equal(Dollars(expectedShipping), price.Shipping);
    }

    [Fact]
    public void Free_shipping_is_decided_after_the_discount()
    {
        var twentyOff = Coupon(CouponKind.FixedAmount, value: 20m);

        var price = _calculator.Calculate(CartWorth("60.00"), twentyOff);

        Assert.Equal(PriceCalculator.FlatShipping, price.Shipping); // 60 - 20 = 40, below the limit
    }

    [Fact]
    public void Free_shipping_coupon_removes_shipping_and_nothing_else()
    {
        var price = _calculator.Calculate(CartWorth("20.00"), Coupon(CouponKind.FreeShipping));

        Assert.Equal(new PriceBreakdown(20.00m, 0m, 0m, 1.60m, 21.60m, CouponStatus.Applied), price);
    }

    [Fact]
    public void Percentage_coupon_reduces_the_subtotal_and_the_tax()
    {
        var price = _calculator.Calculate(CartWorth("100.00"), Coupon(CouponKind.Percentage, value: 10m));

        Assert.Equal(new PriceBreakdown(100.00m, 10.00m, 0m, 7.20m, 97.20m, CouponStatus.Applied), price);
    }

    [Fact]
    public void Half_a_cent_rounds_up()
    {
        // 10% of 55.25 is 5.525. Default .NET rounding gives 5.52, which would short-change the customer.
        var price = _calculator.Calculate(CartWorth("55.25"), Coupon(CouponKind.Percentage, value: 10m));

        Assert.Equal(5.53m, price.Discount);
    }

    [Theory]
    [InlineData("20.01", "20.00")]
    [InlineData("20.00", "20.00")]
    [InlineData("19.99", "19.99")]
    [InlineData("0.00", "0.00")]
    public void Fixed_coupon_never_takes_off_more_than_the_subtotal(string subtotal, string expectedDiscount)
    {
        var price = _calculator.Calculate(CartWorth(subtotal), Coupon(CouponKind.FixedAmount, value: 20m));

        Assert.Equal(Dollars(expectedDiscount), price.Discount);
    }

    [Theory]
    [InlineData("49.99", CouponStatus.MinimumNotMet)]
    [InlineData("50.00", CouponStatus.Applied)]
    public void Coupon_needs_the_minimum_subtotal(string subtotal, CouponStatus expected)
    {
        var coupon = Coupon(CouponKind.Percentage, value: 10m, minimumSubtotal: 50m);

        var price = _calculator.Calculate(CartWorth(subtotal), coupon);

        Assert.Equal(expected, price.CouponStatus);
        Assert.Equal(expected == CouponStatus.Applied, price.Discount > 0);
    }

    [Theory]
    [InlineData(-1, CouponStatus.Expired)] // expired one second ago
    [InlineData(0, CouponStatus.Expired)] //  expires this instant
    [InlineData(1, CouponStatus.Applied)] //  one second left
    public void Coupon_stops_working_at_its_expiry_time(int secondsUntilExpiry, CouponStatus expected)
    {
        var coupon = Coupon(CouponKind.Percentage, value: 10m, expiresAt: Now.AddSeconds(secondsUntilExpiry));

        var price = _calculator.Calculate(CartWorth("100.00"), coupon);

        Assert.Equal(expected, price.CouponStatus);
        Assert.Equal(expected == CouponStatus.Applied, price.Discount > 0);
    }

    [Fact]
    public void Empty_cart_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => _calculator.Calculate([]));
    }

    [Theory]
    [InlineData("10.00", 0)]
    [InlineData("10.00", -1)]
    [InlineData("-0.01", 1)]
    public void Impossible_lines_are_rejected(string unitPrice, int quantity)
    {
        Assert.Throws<ArgumentException>(() => _calculator.Calculate([new CartLine(Dollars(unitPrice), quantity)]));
    }

    [Fact]
    public void One_impossible_line_is_enough_to_reject_the_cart()
    {
        // Added after mutation testing: changing Any() to All() in the guard broke no test.
        CartLine[] lines = [new(10.00m, 1), new(10.00m, 0)];

        Assert.Throws<ArgumentException>(() => _calculator.Calculate(lines));
    }

    /// <summary>
    /// The tests above check chosen examples. This one checks rules that must hold for every cart,
    /// across a grid of awkward prices, quantities and coupons.
    /// </summary>
    [Theory]
    [MemberData(nameof(EveryCombination))]
    public void Price_always_adds_up(decimal unitPrice, int quantity, CouponKind kind, decimal couponValue)
    {
        var price = _calculator.Calculate([new CartLine(unitPrice, quantity)], Coupon(kind, couponValue));

        Assert.InRange(price.Discount, 0m, price.Subtotal);
        Assert.Equal(price.Subtotal - price.Discount + price.Shipping + price.Tax, price.Total);
        Assert.Equal(Math.Round(price.Total, 2), price.Total); // never a fraction of a cent
    }

    public static MatrixTheoryData<decimal, int, CouponKind, decimal> EveryCombination { get; } = new(
        [0m, 0.01m, 0.99m, 33.33m, 49.99m, 99_999.99m],
        [1, 3, 10],
        [CouponKind.Percentage, CouponKind.FixedAmount, CouponKind.FreeShipping],
        [0m, 0.01m, 33m, 100m]);

    private static CartLine[] CartWorth(string subtotal) => [new CartLine(Dollars(subtotal), 1)];

    // C# attributes cannot hold decimals, so money arrives in tests as text. Never as double: 0.1 + 0.2 != 0.3.
    private static decimal Dollars(string amount) =>
        decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

    private static Coupon Coupon(
        CouponKind kind, decimal value = 0m, decimal minimumSubtotal = 0m, DateTimeOffset? expiresAt = null) =>
        new() { Code = "TEST", Kind = kind, Value = value, MinimumSubtotal = minimumSubtotal, ExpiresAt = expiresAt };
}
