namespace Shop.Domain.Pricing;

/// <summary>
/// The only place in the system that decides what a customer pays.
/// Takes the clock as a dependency so tests can choose what time it is.
/// </summary>
public sealed class PriceCalculator(TimeProvider clock)
{
    public const decimal FlatShipping = 5.99m;
    public const decimal FreeShippingThreshold = 50.00m;
    public const decimal TaxRate = 0.08m;

    public PriceBreakdown Calculate(IReadOnlyCollection<CartLine> lines, Coupon? coupon = null)
    {
        if (lines.Count == 0)
        {
            throw new ArgumentException("Cannot price an empty cart.", nameof(lines));
        }

        if (lines.Any(line => line.Quantity < 1 || line.UnitPrice < 0))
        {
            throw new ArgumentException("Quantities must be positive and prices cannot be negative.", nameof(lines));
        }

        var subtotal = lines.Sum(line => line.UnitPrice * line.Quantity);
        var couponStatus = CheckCoupon(coupon, subtotal);
        var activeCoupon = couponStatus == CouponStatus.Applied ? coupon : null;

        var discount = DiscountFor(activeCoupon, subtotal);
        var discountedSubtotal = subtotal - discount;
        var shipping = ShippingFor(activeCoupon, discountedSubtotal);
        var tax = RoundToCents(discountedSubtotal * TaxRate);

        return new PriceBreakdown(
            subtotal,
            discount,
            shipping,
            tax,
            discountedSubtotal + shipping + tax,
            couponStatus);
    }

    private CouponStatus CheckCoupon(Coupon? coupon, decimal subtotal)
    {
        if (coupon is null)
        {
            return CouponStatus.NotProvided;
        }

        if (coupon.ExpiresAt is { } expiresAt && clock.GetUtcNow() >= expiresAt)
        {
            return CouponStatus.Expired;
        }

        return subtotal < coupon.MinimumSubtotal ? CouponStatus.MinimumNotMet : CouponStatus.Applied;
    }

    private static decimal DiscountFor(Coupon? coupon, decimal subtotal) => coupon?.Kind switch
    {
        CouponKind.Percentage => RoundToCents(subtotal * coupon.Value / 100m),
        // A $20 coupon on a $15 cart is worth $15. We never owe the customer money.
        CouponKind.FixedAmount => Math.Min(coupon.Value, subtotal),
        _ => 0m,
    };

    private static decimal ShippingFor(Coupon? coupon, decimal discountedSubtotal) =>
        coupon?.Kind == CouponKind.FreeShipping || discountedSubtotal >= FreeShippingThreshold
            ? 0m
            : FlatShipping;

    // .NET rounds midpoints to the nearest even digit by default (0.125 -> 0.12).
    // Customers and accountants expect 0.13, so the mode is always explicit.
    private static decimal RoundToCents(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);
}
