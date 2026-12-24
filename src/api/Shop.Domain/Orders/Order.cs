namespace Shop.Domain.Orders;

public enum OrderStatus
{
    Pending,
    Paid,
    PaymentFailed,

    /// <summary>The payment provider never answered. The customer may or may not have been charged.</summary>
    PaymentInReview,
}

public sealed class Order
{
    private readonly List<OrderLine> _lines = [];

    private Order()
    {
    }

    public Guid Id { get; private init; }
    public Guid UserId { get; private init; }
    public string IdempotencyKey { get; private init; } = "";

    /// <summary>Hash of the original request, so a key reused for a different cart is detected.</summary>
    public string RequestFingerprint { get; private init; } = "";

    public DateTimeOffset PlacedAt { get; private init; }
    public decimal Total { get; private init; }
    public OrderStatus Status { get; private set; }
    public string? PaymentReference { get; private set; }
    public IReadOnlyList<OrderLine> Lines => _lines;

    public static Order Place(
        Guid userId,
        string idempotencyKey,
        string requestFingerprint,
        decimal total,
        IEnumerable<OrderLine> lines,
        DateTimeOffset placedAt)
    {
        var order = new Order
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            IdempotencyKey = idempotencyKey,
            RequestFingerprint = requestFingerprint,
            Total = total,
            PlacedAt = placedAt,
            Status = OrderStatus.Pending,
        };
        order._lines.AddRange(lines);
        return order;
    }

    public void MarkPaid(string paymentReference)
    {
        MoveTo(OrderStatus.Paid, OrderStatus.Pending, OrderStatus.PaymentInReview);
        PaymentReference = paymentReference;
    }

    public void MarkPaymentFailed() =>
        MoveTo(OrderStatus.PaymentFailed, OrderStatus.Pending, OrderStatus.PaymentInReview);

    public void MarkPaymentInReview() => MoveTo(OrderStatus.PaymentInReview, OrderStatus.Pending);

    private void MoveTo(OrderStatus next, params ReadOnlySpan<OrderStatus> allowedFrom)
    {
        if (!allowedFrom.Contains(Status))
        {
            throw new InvalidOperationException($"An order cannot go from {Status} to {next}.");
        }

        Status = next;
    }
}

public sealed class OrderLine
{
    public required Guid ProductId { get; init; }
    public required string ProductName { get; init; }
    public required decimal UnitPrice { get; init; }
    public required int Quantity { get; init; }
}
