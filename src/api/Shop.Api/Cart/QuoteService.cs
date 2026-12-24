using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;
using Shop.Domain.Catalog;
using Shop.Domain.Pricing;

namespace Shop.Api.Cart;

public sealed record CartItem(Guid ProductId, [property: Range(1, 10)] int Quantity);

public sealed record QuoteResult(
    PriceBreakdown? Price, IReadOnlyDictionary<Guid, Product> Products, IReadOnlyList<Guid> MissingProductIds);

/// <summary>Prices a cart from database prices. The browser sends product ids and quantities, never prices.</summary>
public sealed class QuoteService(ShopDbContext db, PriceCalculator calculator)
{
    public async Task<QuoteResult> QuoteAsync(IReadOnlyList<CartItem> items, string? couponCode, CancellationToken ct)
    {
        var ids = items.Select(i => i.ProductId).ToList();
        var products = await db.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var missing = ids.Where(id => !products.ContainsKey(id)).ToList();
        if (missing.Count > 0)
        {
            return new QuoteResult(null, products, missing);
        }

        var code = couponCode?.Trim().ToUpperInvariant();
        var coupon = string.IsNullOrEmpty(code) ? null : await db.Coupons.AsNoTracking().SingleOrDefaultAsync(c => c.Code == code, ct);
        var price = calculator.Calculate([.. items.Select(i => new CartLine(products[i.ProductId].Price, i.Quantity))], coupon);
        if (!string.IsNullOrEmpty(code) && coupon is null)
        {
            price = price with { CouponStatus = CouponStatus.Unknown };
        }

        return new QuoteResult(price, products, []);
    }
}
