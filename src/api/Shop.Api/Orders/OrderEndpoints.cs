using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Auth;
using Shop.Api.Cart;
using Shop.Api.Data;
using Shop.Domain.Orders;

namespace Shop.Api.Orders;

public sealed record CheckoutRequest(
    [property: Required, MinLength(1), MaxLength(50), UniqueProducts] IReadOnlyList<CartItem> Items,
    [property: StringLength(30)] string? CouponCode,
    decimal ExpectedTotal,
    [property: Required, StringLength(200)] string PaymentToken);

public sealed record OrderLineResponse(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity);

public sealed record OrderResponse(
    Guid Id, OrderStatus Status, decimal Total, DateTimeOffset PlacedAt, IReadOnlyList<OrderLineResponse> Lines)
{
    public static OrderResponse From(Order order) => new(
        order.Id,
        order.Status,
        order.Total,
        order.PlacedAt,
        [.. order.Lines.Select(l => new OrderLineResponse(l.ProductId, l.ProductName, l.UnitPrice, l.Quantity))]);
}

public static class OrderEndpoints
{
    public static void MapOrders(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/api/orders").WithTags("Orders").RequireAuthorization();
        orders.MapPost("/", CheckoutAsync)
            .Produces<OrderResponse>()
            .ProducesProblem(401)
            .ProducesProblem(402)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .ProducesValidationProblem();
        orders.MapGet("/{id:guid}", GetAsync).Produces<OrderResponse>().ProducesProblem(401).ProducesProblem(404);
    }

    private static async Task<IResult> CheckoutAsync(
        CheckoutRequest request,
        [FromHeader(Name = "Idempotency-Key"), Required, StringLength(100, MinimumLength = 16)] string idempotencyKey,
        ClaimsPrincipal user,
        CheckoutService checkout,
        CancellationToken ct)
    {
        var result = await checkout.CheckoutAsync(user.UserId(), idempotencyKey, request, ct);
        return result switch
        {
            CheckoutResult.Completed { Order.Status: OrderStatus.PaymentFailed } =>
                ApiProblem.Create(402, "payment_declined", "Your payment was declined. You have not been charged."),
            CheckoutResult.Completed completed => Results.Ok(OrderResponse.From(completed.Order)),
            CheckoutResult.ProductsMissing missing => CartEndpoints.ProductsMissing(missing.ProductIds),
            CheckoutResult.PriceChanged changed => ApiProblem.Create(
                409, "price_changed", "The price changed since you last saw it.", ("currentPrice", changed.CurrentPrice)),
            CheckoutResult.OutOfStock soldOut => ApiProblem.Create(
                409, "out_of_stock", "There is not enough stock left for this order.", ("productId", soldOut.ProductId)),
            CheckoutResult.KeyReusedForDifferentCart => ApiProblem.Create(
                422, "idempotency_key_reused", "This Idempotency-Key was already used for a different order."),
            _ => throw new InvalidOperationException($"Unhandled checkout result {result.GetType().Name}."),
        };
    }

    private static async Task<IResult> GetAsync(
        Guid id, ClaimsPrincipal user, ShopDbContext db, CancellationToken ct)
    {
        var userId = user.UserId();
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == id && o.UserId == userId, ct);

        // Someone else's order is "not found", not "forbidden": a 403 would confirm that the order exists.
        return order is null
            ? ApiProblem.Create(404, "order_not_found", "This order does not exist.")
            : Results.Ok(OrderResponse.From(order));
    }
}
