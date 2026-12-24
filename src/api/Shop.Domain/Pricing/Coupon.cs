namespace Shop.Domain.Pricing;

public enum CouponKind
{
    Percentage,
    FixedAmount,
    FreeShipping,
}

public sealed class Coupon
{
    public required string Code { get; init; }
    public required CouponKind Kind { get; init; }

    /// <summary>Percent (10 = 10%) or dollars, depending on <see cref="Kind"/>. Ignored for free shipping.</summary>
    public decimal Value { get; init; }

    public decimal MinimumSubtotal { get; init; }

    /// <summary>First instant at which the coupon no longer works. Null means it never expires.</summary>
    public DateTimeOffset? ExpiresAt { get; init; }
}
