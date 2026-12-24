# Answers

Try first. Reading an answer feels like learning, but finding it is.

## The bug hunt

| Bug                | Cause                                               | Level       | Take away                                                      |
| ------------------ | --------------------------------------------------- | ----------- | -------------------------------------------------------------- |
| 01 free shipping   | `>` instead of `>=` in `ShippingFor`                | Unit        | Test the limit itself, not values near it                      |
| 02 missing cent    | Rounding mode removed, so .NET rounds 5.525 to 5.52 | Unit        | Pick numbers that end exactly on half a cent                   |
| 03 too much tax    | Tax calculated before the discount                  | Unit        | Compare the whole result, not only the discount                |
| 04 sold too many   | Reads the stock, then writes it back                | Integration | Only simultaneous requests and a real database show it         |
| 05 strange order   | The query no longer checks who owns the order       | Integration | Every endpoint with an id needs a test with the wrong customer |
| 06 shrinking stock | Stock not returned after a declined payment         | Integration | Check the effect, not only the answer                          |
| 07 charged anyway  | A timeout is treated as "declined"                  | Integration | "I do not know" is a third answer                              |
| 08 search percent  | `%` reaches the database as a wildcard              | Integration | Try special characters in every text field                     |
| 09 paid twice      | A new idempotency key for every click               | Angular     | Both sides must keep their part of the agreement               |
| 10 cart count      | Counts lines instead of items                       | Angular     | One mug and one lamp would hide it. Use two of something       |
| 11 dead buttons    | An invisible layer covers the page                  | E2E         | Only a real browser knows what is on top                       |
| 12 no next page    | A field was renamed in the JSON                     | Contract    | Tests that share a class with the code rename along with it    |

**About 04.** You cannot reproduce this by hand, and a test that buys one after the other stays green. The second test
that fails, `Carts_with_the_same_items_in_opposite_order_do_not_deadlock`, ends with a stock of 99 or so instead of 80 for the same reason:
updates overwrite each other.

**About 07.** By hand, the test card "bank does not answer" still behaves correctly, because the demo uses the sandbox
gateway and the bug is in the real one. That is an important lesson about sandboxes: they test everything except the
part they replace. `HttpPaymentGatewayTests` fills that hole.

**About 12.** The website asks for `totalItems` and gets nothing, so it thinks there is one page. No error anywhere. The
API team is right that their own tests pass.

## B. Holes in the net

Change `HttpOnly = true` to `false` in `Program.cs`. All 60 integration tests stay green, but now any malicious script on
the page can steal a customer's session. This test closes the hole. Add it to `AccountTests.cs`:

```csharp
[Fact]
public async Task Session_cookie_cannot_be_read_by_scripts_or_sent_from_other_sites()
{
    using var client = api.CreateClient();

    var response = await RegisterAsync(client, NewEmail());

    var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
    Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
}
```

If you tried the length limits instead (coupon 30, search 100), you saw `ContractTests` turn red: limits are part of the
contract. That is a nice example of a test catching more than its name suggests.

Not every hole needs closing. If you found one that would hurt nobody, being able to explain why you leave it open is a
correct answer too.

## C. The order that got stuck

The order stays `Pending` forever. The items are out of stock, and the customer may have been charged.

A real shop runs a small job every few minutes: find orders that are `Pending` or `PaymentInReview` for longer than, say,
15 minutes, ask the payment provider what happened to that order id, and then mark it as paid, or as failed and return
the stock. Tests it needs: provider says paid, says failed, does not know the order, does not answer, and the job running
twice at the same time. Also an alert when the number of such orders grows.

## D. Cancelling an order

**Questions**

1. 30 minutes from when: placing the order or paying for it? Is exactly 30:00 still allowed?
2. Which orders? Paid ones, surely. What about orders in payment review?
3. What if the parcel is already packed?
4. Is the money returned immediately? What if the refund fails or the provider does not answer?
5. Do the items go back in stock?
6. Can a customer cancel part of an order?
7. Is a coupon that works once usable again?
8. What does the customer see and receive?

**States**: `Paid → Cancelling → Cancelled`. A refund can fail or stay unanswered, just like a payment, so there is a
state in between. Forbidden: cancelling twice, cancelling a failed order.

**Tests**

| Level       | Test                                                                            |
| ----------- | ------------------------------------------------------------------------------- |
| Unit        | 29:59 is allowed, 30:00 follows the answer to question 1, 30:01 is not          |
| Unit        | All allowed and forbidden moves between states                                  |
| Integration | Cancelling refunds the exact amount and returns the stock                       |
| Integration | Cancelling twice, also at the same moment, refunds once                         |
| Integration | Refund without an answer: the order stays in `Cancelling`, the stock stays put  |
| Integration | Cancelling someone else's order is a 404 and changes nothing                    |
| Angular     | The button disappears after 30 minutes, and a late click explains why it failed |
| E2E         | One: buy, cancel, see that it is cancelled                                      |

The late click is the interesting one: the page was opened at minute 29 and clicked at minute 31. Hiding a button is never
a check. The server decides.

## Lesson 4: the ending without a test

`404 product_not_found`. `QuoteTests` checks it for the cart, but nothing checks it for the checkout. It happens when a
product is removed while it is still in somebody's cart. Add this to `CheckoutTests.cs`:

```csharp
[Fact]
public async Task Product_that_no_longer_exists_stops_the_checkout()
{
    var available = await api.CreateProductAsync(stock: 5);
    var shopper = await api.CreateShopperAsync();
    List<CartItem> items = [new(available.Id, 1), new(Guid.NewGuid(), 1)];

    var response = await shopper.CheckoutAsync(new CheckoutRequest(items, null, 20.00m, "tok_visa"));

    await response.AssertProblemAsync(HttpStatusCode.NotFound, "product_not_found");
    Assert.Equal(5, await api.StockOfAsync(available));
    Assert.Empty(await api.OrdersContainingAsync(available));
}
```

The product that does exist is in the cart for a reason: it shows that nothing was reserved or ordered.

To prove that it can fail, let `ProductsMissing` in `OrderEndpoints.cs` return `Results.Ok()`. The 60 existing tests stay
green. Only yours turns red.

## Lesson 13: the last relative

**1.** The search text. The box stops at 100 characters, but the address does not, and the API refuses anything longer. So a
link with a very long `?q=` ends in "We could not load the products", with a "Try again" button that cannot work.

It belongs in an Angular test, like the others: open the page with a `q` of 101 characters and check what is sent, or what
the customer is told. Cutting the text to 100 characters is enough for a fix. Severity is low, so "we know, and we leave it"
is also a fair answer, if you wrote it down.

**2.** It says `1 products`. That gets its own small pull request, so that both changes stay easy to read and to undo. A test
is not worth it.

## Lesson 2: product reviews

**Questions**: Whole stars or halves? From 1 or from 0? Is a text of only spaces a text? Do 500 characters include emoji,
and how are they counted? What does "bought" mean: paid, delivered, not returned? One review per product or per order? Can
it be changed? Who sees it, and is it checked first?

**Tests**: rating 0, 1, 5, 6 and missing. Text missing, empty, 500 and 501 characters. Bought, never bought, bought but
payment failed. Second review for the same product. Two at the same moment. Not signed in. `<script>` in the text is shown
as text. Changing somebody else's review.
