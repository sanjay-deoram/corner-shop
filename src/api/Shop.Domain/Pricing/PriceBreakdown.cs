namespace Shop.Domain.Pricing;

public enum CouponStatus
{
    NotProvided,
    Applied,
    Unknown,
    Expired,
    MinimumNotMet,
}

public sealed record CartLine(decimal UnitPrice, int Quantity);

public sealed record PriceBreakdown(
    decimal Subtotal,
    decimal Discount,
    decimal Shipping,
    decimal Tax,
    decimal Total,
    CouponStatus CouponStatus);
