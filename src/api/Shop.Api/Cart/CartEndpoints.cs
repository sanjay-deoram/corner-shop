using System.ComponentModel.DataAnnotations;
using Shop.Domain.Pricing;

namespace Shop.Api.Cart;

public sealed record QuoteRequest(
    [property: Required, MinLength(1), MaxLength(50), UniqueProducts] IReadOnlyList<CartItem> Items,
    [property: StringLength(30)] string? CouponCode);

public static class CartEndpoints
{
    public static void MapCart(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/cart/quote", QuoteAsync)
            .WithTags("Cart")
            .Produces<PriceBreakdown>()
            .ProducesProblem(404)
            .ProducesValidationProblem();

    public static IResult ProductsMissing(IReadOnlyList<Guid> ids) =>
        ApiProblem.Create(404, "product_not_found", "Some products in the cart no longer exist.", ("productIds", ids));

    private static async Task<IResult> QuoteAsync(QuoteRequest request, QuoteService quotes, CancellationToken ct)
    {
        var quote = await quotes.QuoteAsync(request.Items, request.CouponCode, ct);
        return quote.Price is null ? ProductsMissing(quote.MissingProductIds) : Results.Ok(quote.Price);
    }
}
