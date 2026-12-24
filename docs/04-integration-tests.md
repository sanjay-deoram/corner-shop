# 4. Integration tests

Read alongside: `src/api/Shop.Api/Orders/CheckoutService.cs` and `tests/Shop.IntegrationTests`

Unit tests prove the rules. They cannot prove that the SQL is right, that the login is checked, or that two
customers cannot buy the last item together. For an online shop, this level finds the most expensive bugs.

## The setup

`Infrastructure/ShopApi.cs` starts the real API in memory (`WebApplicationFactory`) with a real PostgreSQL in a
throwaway container (`Testcontainers`). Tests send HTTP requests, like any client.

**One thing is fake: the payment provider.** The rule is to _fake what you do not own, use the real thing for
what you do_. The database is ours, and its behaviour is half of what we are testing.

### Why not an in-memory database?

EF Core has one, and it is tempting because it needs no Docker. It has no row locks, no unique indexes, no check
constraints and no SQL. `Twenty_customers_cannot_buy_five_items` depends on all of that. Even SQLite differs from
PostgreSQL in locking and text comparison. Use the engine and version you run in production.

|              | In-memory database | Real database in a container     |
| ------------ | ------------------ | -------------------------------- |
| Start-up     | None               | A few seconds, once per run      |
| Needs Docker | No                 | Yes                              |
| Finds        | Wiring mistakes    | Also SQL, locking and migrations |

## Tests that do not disturb each other

All tests share one database and run in parallel. That works because of one rule:

> **Every test creates the data it needs, and looks only at its own data.**

```csharp
var product = await api.CreateProductAsync(stock: 5);   // nobody else knows this product
var shopper = await api.CreateShopperAsync();           // a brand-new customer
```

The alternative is emptying the database before each test (the `Respawn` library does this). Then tests have to
run one after another, and the suite gets slower with every test. Choose it when old code cannot be separated by
customer or product.

What you must never do is rely on data another test left behind, or on "the first product in the table".

## What happens when a customer pays

This is `CheckoutService.cs` in one picture. Each box without an arrow going out is a way it can end:

```mermaid
flowchart TD
    start(["Customer presses Pay"]) --> seen{{"Seen this key before?"}}
    seen -- "yes,<br/>same cart" --> replay["The first<br/>answer again"]
    seen -- "yes,<br/>other cart" --> reused["422<br/>idempotency_key_reused"]
    seen -- no --> exists{{"Do all products<br/>still exist?"}}
    exists -- no --> missing["404<br/>product_not_found"]
    exists -- yes --> price{{"Still the price<br/>the customer saw?"}}
    price -- no --> changed["409<br/>price_changed"]
    price -- yes --> reserve{{"Save the order and<br/>reserve the stock,<br/>all or nothing"}}
    reserve -- not enough --> sold["409<br/>out_of_stock"]
    reserve -- reserved ---> charge{{"Ask the<br/>payment provider"}}
    charge -- approved --> paid["Paid"]
    charge -- declined --> failed["402<br/>payment_declined<br/>stock goes back"]
    charge -- no answer --> review["In review<br/>stock stays<br/>reserved"]
    class paid,replay good
    class failed,sold,changed,missing,reused bad

    classDef good fill:#dff3e4,stroke:#1d7a3e,color:#0b3018
    classDef bad fill:#fde2e0,stroke:#b3261e,color:#3b0906
```

A picture like this is also a tool. Write the name of a test next to every ending, and the ones without a name are your
holes. This one has exactly one hole. You will find it in "Try it" below.

## The four tests every shop needs

### 1. Two customers, one item

This looks correct and is wrong:

```csharp
var product = await db.Products.SingleAsync(p => p.Id == id);
if (product.Stock < quantity) return OutOfStock;
product.Stock -= quantity;
await db.SaveChangesAsync();
```

```mermaid
sequenceDiagram
    participant Anna
    participant DB as Database
    participant Ben
    Note over DB: stock is 1
    Anna->>DB: how many are left?
    DB-->>Anna: 1
    Ben->>DB: how many are left?
    DB-->>Ben: 1
    Anna->>DB: set stock to 0
    Note over Anna: order paid
    Ben->>DB: set stock to 0
    Note over Ben: order paid
    Note over DB: stock is 0, sold 2
```

Two orders, one item, and the stock never even goes below zero, so no alarm rings. The fix is to check and
change in **one** SQL statement, and see how many rows changed:

```csharp
var updated = await db.Products
    .Where(p => p.Id == line.ProductId && p.Stock >= line.Quantity)
    .ExecuteUpdateAsync(set => set.SetProperty(p => p.Stock, p => p.Stock - line.Quantity), ct);
```

```mermaid
sequenceDiagram
    participant Anna
    participant DB as Database
    participant Ben
    Note over DB: stock is 1
    Anna->>DB: take 1, but only if there is 1
    Note over DB: row is locked
    Ben->>DB: take 1, but only if there is 1
    Note over Ben: has to wait
    DB-->>Anna: 1 row changed
    Note over Anna: order paid
    DB-->>Ben: 0 rows changed
    Note over Ben: sold out
    Note over DB: stock is 0, sold 1
```

A test that buys one after the other passes with both versions. `Twenty_customers_cannot_buy_five_items` sends 20
requests at once with `Task.WhenAll`, and only the correct version passes. This is bug 04. Try it.

### 2. The same request, twice

Customers double-click. Phones retry. So the website sends an `Idempotency-Key` with each purchase: the same key
means the same purchase. `IdempotencyTests` checks it from all sides. The nastiest case is
`Simultaneous_copies_of_the_last_item_all_get_the_same_order`: if the code reserved the stock **before** saving the
order, the second copy would hear "sold out" because of its own twin.

```mermaid
sequenceDiagram
    participant Phone
    participant Shop
    participant Bank
    Phone->>Shop: pay, key abc
    Shop->>Bank: charge $64.80
    Bank-->>Shop: approved
    Shop--xPhone: "thank you" gets lost
    Note over Phone: customer presses Pay again
    Phone->>Shop: pay, key abc
    Note over Shop: key abc is known
    Shop-->>Phone: the same order, no new charge
```

### 3. No answer from someone else's system

A payment can be approved, declined, or **unknown**. A timeout does not mean "no". The bank may have taken the
money and only the answer got lost. Treating unknown as declined gives you customers who paid and have no order.

`HttpPaymentGatewayTests` runs a small local server (`WireMock`) that answers with a 500, with nonsense, or five
seconds late while we wait only 200 milliseconds. You cannot ask the real provider to fail on demand, so you build one that does.

### 4. Someone else's data

`Customers_cannot_read_each_others_orders` logs in as Mallory and asks for Alice's order. Forgetting this check is
one of the most common serious security holes in web applications, and it is one missing condition in one query.
**Every endpoint that takes an id gets this test.** We answer 404, not 403, because "forbidden" would confirm that
the order exists.

## The contract with the website

`contracts/openapi.json` describes the API. The Angular types are generated from it:

```mermaid
flowchart LR
    api["API<br/>(C#)"] -- "ContractTests:<br/>still the same?" --> file["contracts/openapi.json"]
    file -- "contract:update<br/>writes the types" --> types["schema.d.ts"]
    types -- "compiler:<br/>does it fit?" --> web["Website<br/>(Angular)"]
```

If someone renames a field:

1. `ContractTests` fails, because the API no longer matches the file.
2. The developer runs `npm run contract:update`, and the change shows up in the pull request.
3. If the website used that field, it no longer compiles.

Bug 12 renames one JSON field. 59 of our 60 integration tests still pass, because they read the response with the
same C# class that wrote it. Only the contract test notices.

## Check the starting point

A true story from building this repository. This test was green:

```csharp
await shopper.PostAsync("/api/auth/logout", ...);
Assert.Equal(HttpStatusCode.Unauthorized, await StatusOfMeAsync(shopper));
```

Login was completely broken at the time. Nobody was ever logged in, so "logged out" was true from the start. The
test now first asserts that the customer **is** logged in. Whenever you test that something ends, disappears or is
refused, prove first that it was there.

## How not to do it

| Bad habit                                        | What goes wrong                                                      |
| ------------------------------------------------ | -------------------------------------------------------------------- |
| Only check the status code                       | A 409 can mean "sold out" or "price changed". Check the `code` too   |
| Only check the response                          | It says "declined", but did the stock come back? Look at the effect  |
| Call the real payment provider                   | Slow, breaks when they have a bad day, and cannot simulate a timeout |
| Repeat all price rules through HTTP              | Much slower, and finds nothing the unit tests did not                |
| Different settings for tests than for production | Our tests run the real migrations and keep the cookie `Secure`       |

## Try it

1. Bugs 04 to 08 and 12. For 04, first write a test that buys the items one after another, and see it stay green.
2. Take the picture of the checkout, and write the name of a test in `tests/Shop.IntegrationTests/Checkout` next to every
   ending. One ending has none. Write that test, and prove that it can fail. The answer is in
   [exercises/answers.md](../exercises/answers.md).

Next: [Angular tests](05-angular-tests.md)
