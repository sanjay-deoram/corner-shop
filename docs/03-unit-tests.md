# 3. Unit tests

Read alongside: `src/api/Shop.Domain/Pricing/PriceCalculator.cs` and
`tests/Shop.UnitTests/Pricing/PriceCalculatorTests.cs`

## The shape of a test

```csharp
[Fact]
public void Free_shipping_is_decided_after_the_discount()
{
    var twentyOff = Coupon(CouponKind.FixedAmount, value: 20m);      // arrange: the situation

    var price = _calculator.Calculate(CartWorth("60.00"), twentyOff); // act: one thing happens

    Assert.Equal(PriceCalculator.FlatShipping, price.Shipping);       // assert: what must be true
}
```

- **The name is a sentence about the business.** When it fails at 5 p.m. on a Friday, the name alone should
  tell someone what is broken. `Test1` or `CalculateTest` does not.
- **One reason to fail.** Several asserts are fine if they describe one outcome.
- **Only the details that matter.** The helpers `CartWorth` and `Coupon` hide everything the reader does not need.

`[Fact]` is one test. `[Theory]` runs the same test for each row of data. Use it for edges and tables.

## Expected values are written, not calculated

```csharp
// 25.00 + 5.99 shipping + 2.00 tax (8% of 25.00)
Assert.Equal(new PriceBreakdown(25.00m, 0m, 5.99m, 2.00m, 32.99m, CouponStatus.NotProvided), price);
```

Someone worked these numbers out by hand. If the test calculated `subtotal * TaxRate` itself, it would repeat the
code's own mistake and agree with it.

## Code that can be tested

Whether a test is easy to write is mostly decided by the code. `PriceCalculator` is easy because of three choices:

1. **It has no database or HTTP.** All of `Shop.Domain` is like that, so 252 tests finish in about a second.
2. **The clock is passed in** (`TimeProvider`). Tests set the time with `FakeTimeProvider`. Code that calls
   `DateTime.Now` can only be tested by waiting.
3. **It returns a result** instead of changing something elsewhere.

When code is hard to test, say so in the pull request. It is useful feedback about the design, not a complaint.

## Money

- `decimal`, never `double`. In `double`, 0.1 + 0.2 is not 0.3.
- Always state how to round. .NET rounds 5.525 to 5.52 by default ("to even"). Customers expect 5.53.
- C# attributes cannot contain decimals, so our tests pass amounts as text.

## Rules that hold for every input

Examples check chosen cases. `Price_always_adds_up` checks a **rule** over 216 combinations: the discount is
never more than the subtotal, the parts add up to the total, and no total contains half a cent. Rules like that
find the combination nobody thought of. (Libraries such as FsCheck generate the inputs for you. A grid is
enough to start.)

## How not to do it

Open `tests/Shop.AntiPatterns/HowNotToTestPrices.cs`. All seven tests are green. Now break the shop:

```bash
npm run bug start 01
dotnet test --project tests/Shop.AntiPatterns   # still green
npm run test:unit                               # red
npm run bug stop
```

The same happens with bugs 02 and 03. **A test that cannot fail is worse than no test**, because people trust it.

| Bad habit                          | What goes wrong                                      | Do this                                         |
| ---------------------------------- | ---------------------------------------------------- | ----------------------------------------------- |
| Assert that the result is not null | Proves the code ran, not that it was right           | Assert the exact value                          |
| Test 30 and 100 for a limit of 50  | Misses `>` versus `>=`                               | 49.99, 50.00, 50.01                             |
| Repeat the formula in the test     | Repeats the mistake                                  | Work it out by hand                             |
| Use the real clock                 | Fails one day for no reason                          | Pass in a `TimeProvider`                        |
| Test private methods               | Breaks when code is tidied, although nothing changed | Test through the public method                  |
| Mock everything                    | Tests that your mocks return what you told them to   | Real objects. Fake only what you do not control |

## Is the suite any good?

**Coverage** tells you which lines never ran. That is useful for finding holes:

```bash
dotnet test --project tests/Shop.UnitTests --coverage
```

It cannot tell you whether anything was checked. `Test1` in the anti-patterns adds coverage and checks nothing. So
never make a coverage percentage the goal: people will reach it with tests like that one.

**Mutation testing** answers the better question. A tool changes your code (`>=` to `>`, `+` to `-`) and runs the
tests. If they stay green, the change "survived" and you have found a hole:

```mermaid
flowchart LR
    change["Tool breaks<br/>one line"] --> run["Run the tests"]
    run --> q{"Any test red?"}
    q -- yes --> killed["Killed<br/>your tests noticed"]
    q -- no --> survived["Survived<br/>nobody noticed"]
    survived --> write["Write the<br/>missing test"]
    class killed good
    class survived bad

    classDef good fill:#dff3e4,stroke:#1d7a3e,color:#0b3018
    classDef bad fill:#fde2e0,stroke:#b3261e,color:#3b0906
```

```bash
npm run test:mutation      # about 20 seconds, then open the HTML report it names
```

When we first ran it here, all 250 tests were green but the score was 82%. One survivor changed `Any` to `All` in the
guard against impossible carts, and no test noticed, because every test used a cart with a single line. The test
`One_impossible_line_is_enough_to_reject_the_cart` exists because of that. The score is now 100% (we ignore
changes to message texts). Do not chase 100% everywhere. Use it on rules about money, not on glue code.

## When not to write a unit test

Skip code without decisions: properties, mapping, a method that only calls the framework. An integration test
covers those on its way to something interesting.

## Try it

1. Bugs 01, 02 and 03: [exercises/README.md](../exercises/README.md).
2. Delete `MidpointRounding.AwayFromZero` in `PriceCalculator`. Which tests fail? Read only the message: could
   you find the problem from that?

Next: [Integration tests](04-integration-tests.md)
