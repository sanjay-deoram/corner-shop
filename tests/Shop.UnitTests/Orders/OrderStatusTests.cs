using Shop.Domain.Orders;

namespace Shop.UnitTests.Orders;

/// <summary>
/// State-transition tests. The table lists every (from, action) pair, including the forbidden ones,
/// because the expensive bugs are moves that should have been impossible, such as Paid -> PaymentFailed.
/// </summary>
public sealed class OrderStatusTests
{
    public enum Move
    {
        Pay,
        Fail,
        Review,
    }

    [Fact]
    public void New_order_is_pending_and_records_what_the_customer_agreed_to()
    {
        var userId = Guid.NewGuid();
        var line = new OrderLine { ProductId = Guid.NewGuid(), ProductName = "Mug", UnitPrice = 14.50m, Quantity = 2 };
        var placedAt = new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

        var order = Order.Place(userId, "key-1", "fingerprint-1", 37.31m, [line], placedAt);

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal((userId, "key-1", "fingerprint-1"), (order.UserId, order.IdempotencyKey, order.RequestFingerprint));
        Assert.Equal((37.31m, placedAt), (order.Total, order.PlacedAt));
        Assert.Same(line, Assert.Single(order.Lines));
        Assert.NotEqual(Guid.Empty, order.Id);
    }

    [Theory]
    [InlineData(OrderStatus.Pending, Move.Pay, OrderStatus.Paid)]
    [InlineData(OrderStatus.Pending, Move.Fail, OrderStatus.PaymentFailed)]
    [InlineData(OrderStatus.Pending, Move.Review, OrderStatus.PaymentInReview)]
    [InlineData(OrderStatus.PaymentInReview, Move.Pay, OrderStatus.Paid)]
    [InlineData(OrderStatus.PaymentInReview, Move.Fail, OrderStatus.PaymentFailed)]
    public void Allowed_moves(OrderStatus from, Move move, OrderStatus expected)
    {
        var order = OrderIn(from);

        Apply(order, move);

        Assert.Equal(expected, order.Status);
    }

    [Theory]
    [InlineData(OrderStatus.Paid, Move.Pay)]
    [InlineData(OrderStatus.Paid, Move.Fail)]
    [InlineData(OrderStatus.Paid, Move.Review)]
    [InlineData(OrderStatus.PaymentFailed, Move.Pay)]
    [InlineData(OrderStatus.PaymentFailed, Move.Fail)]
    [InlineData(OrderStatus.PaymentFailed, Move.Review)]
    [InlineData(OrderStatus.PaymentInReview, Move.Review)]
    public void Forbidden_moves_throw_and_change_nothing(OrderStatus from, Move move)
    {
        var order = OrderIn(from);

        Assert.Throws<InvalidOperationException>(() => Apply(order, move));

        Assert.Equal(from, order.Status);
    }

    [Fact]
    public void Paying_records_the_payment_reference()
    {
        var order = OrderIn(OrderStatus.Pending);

        order.MarkPaid("ch_123");

        Assert.Equal("ch_123", order.PaymentReference);
    }

    private static void Apply(Order order, Move move)
    {
        switch (move)
        {
            case Move.Pay:
                order.MarkPaid("ch_test");
                break;
            case Move.Fail:
                order.MarkPaymentFailed();
                break;
            case Move.Review:
                order.MarkPaymentInReview();
                break;
        }
    }

    private static Order OrderIn(OrderStatus status)
    {
        var order = Order.Place(Guid.NewGuid(), "key", "fingerprint", 10m, [], DateTimeOffset.UnixEpoch);
        switch (status)
        {
            case OrderStatus.Paid:
                order.MarkPaid("ch_test");
                break;
            case OrderStatus.PaymentFailed:
                order.MarkPaymentFailed();
                break;
            case OrderStatus.PaymentInReview:
                order.MarkPaymentInReview();
                break;
        }

        return order;
    }
}
