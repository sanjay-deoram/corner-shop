using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Cart;
using Shop.Api.Data;
using Shop.Api.Payments;
using Shop.Domain.Orders;
using Shop.Domain.Pricing;

namespace Shop.Api.Orders;

public abstract record CheckoutResult
{
    public sealed record Completed(Order Order) : CheckoutResult;
    public sealed record ProductsMissing(IReadOnlyList<Guid> ProductIds) : CheckoutResult;
    public sealed record PriceChanged(PriceBreakdown CurrentPrice) : CheckoutResult;
    public sealed record OutOfStock(Guid ProductId) : CheckoutResult;
    public sealed record KeyReusedForDifferentCart : CheckoutResult;
}

public sealed class CheckoutService(
    ShopDbContext db, QuoteService quotes, IPaymentGateway payments, TimeProvider clock)
{
    public async Task<CheckoutResult> CheckoutAsync(
        Guid userId, string idempotencyKey, CheckoutRequest request, CancellationToken ct)
    {
        var fingerprint = Fingerprint(request);
        if (await FindByKeyAsync(userId, idempotencyKey, ct) is { } previous)
        {
            return Replay(previous, fingerprint);
        }

        var quote = await quotes.QuoteAsync(request.Items, request.CouponCode, ct);
        if (quote.Price is null)
        {
            return new CheckoutResult.ProductsMissing(quote.MissingProductIds);
        }

        // The customer agreed to a price. If it moved since they saw it, ask again instead of charging the new one.
        if (quote.Price.Total != request.ExpectedTotal)
        {
            return new CheckoutResult.PriceChanged(quote.Price);
        }

        var order = Order.Place(
            userId,
            idempotencyKey,
            fingerprint,
            quote.Price.Total,
            request.Items.Select(item => new OrderLine
            {
                ProductId = item.ProductId,
                ProductName = quote.Products[item.ProductId].Name,
                UnitPrice = quote.Products[item.ProductId].Price,
                Quantity = item.Quantity,
            }),
            clock.GetUtcNow());

        try
        {
            if (await SaveAndReserveStockAsync(order, ct) is { } soldOutProductId)
            {
                return new CheckoutResult.OutOfStock(soldOutProductId);
            }
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation(ShopDbContext.UniqueIdempotencyKeyIndex))
        {
            // A second request with the same key arrived while the first was still running.
            db.ChangeTracker.Clear();
            var winner = await FindByKeyAsync(userId, idempotencyKey, ct);
            return Replay(winner!, fingerprint);
        }

        // From here on, ignore the browser disconnecting: money is moving and the result must be recorded.
        await TakePaymentAsync(order, request.PaymentToken, CancellationToken.None);
        return new CheckoutResult.Completed(order);
    }

    /// <returns>Null when everything was reserved, otherwise the product that ran out.</returns>
    private async Task<Guid?> SaveAndReserveStockAsync(Order order, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Insert the order before touching stock. A duplicate request then stops at the unique index
        // instead of competing with its twin for the last item.
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        // Always lock rows in the same order, so two carts holding A+B and B+A cannot deadlock.
        foreach (var line in order.Lines.OrderBy(l => l.ProductId))
        {
            // The check and the decrement are one SQL statement. Reading stock first and writing it
            // afterwards would let two customers both see "1 left".
            var updated = await db.Products
                .Where(p => p.Id == line.ProductId && p.Stock >= line.Quantity)
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.Stock, p => p.Stock - line.Quantity), ct);
            if (updated == 0)
            {
                return line.ProductId; // Disposing the transaction rolls back the order and earlier lines.
            }
        }

        await transaction.CommitAsync(ct);
        return null;
    }

    private async Task TakePaymentAsync(Order order, string paymentToken, CancellationToken ct)
    {
        var payment = await payments.ChargeAsync(new ChargeRequest(order.Id, order.Total, paymentToken), ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        switch (payment.Outcome)
        {
            case PaymentOutcome.Approved:
                order.MarkPaid(payment.Reference!);
                break;
            case PaymentOutcome.Declined:
                order.MarkPaymentFailed();
                await ReturnStockAsync(order, ct);
                break;
            default:
                // Keep the stock. If the charge did go through, the customer has bought these items.
                order.MarkPaymentInReview();
                break;
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task ReturnStockAsync(Order order, CancellationToken ct)
    {
        foreach (var line in order.Lines.OrderBy(l => l.ProductId))
        {
            await db.Products
                .Where(p => p.Id == line.ProductId)
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.Stock, p => p.Stock + line.Quantity), ct);
        }
    }

    private Task<Order?> FindByKeyAsync(Guid userId, string key, CancellationToken ct) =>
        db.Orders.SingleOrDefaultAsync(o => o.UserId == userId && o.IdempotencyKey == key, ct);

    private static CheckoutResult Replay(Order previous, string fingerprint) =>
        previous.RequestFingerprint == fingerprint
            ? new CheckoutResult.Completed(previous)
            : new CheckoutResult.KeyReusedForDifferentCart();

    private static string Fingerprint(CheckoutRequest request) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(request))));
}
