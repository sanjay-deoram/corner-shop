# 2. Designing tests

Before writing a test, you decide **which** test. Four techniques cover most of the work, and they need no code.

## Groups: one example per kind

Inputs that are treated the same way belong to one group, and one example per group is enough. A quantity can
be too low (0 and below), fine (1 to 10) or too high (11 and above). Testing 3, 4, 5 and 6 repeats one test
four times.

The textbook name is _equivalence partitioning_.

## Edges: where groups meet

Bugs sit at the borders, because that is where someone typed `>` instead of `>=`. So test both sides of each
border and the border itself:

```csharp
[Theory]
[InlineData("49.99", "5.99")] // one cent below the limit
[InlineData("50.00", "0")] //    exactly on it
[InlineData("50.01", "0")] //    one cent above
public void Ships_free_from_50_dollars(string subtotal, string expectedShipping)
```

If you remember one technique, remember this one (_boundary value analysis_). It works for amounts, quantities,
text lengths, page numbers and moments in time. Look up `Coupon_stops_working_at_its_expiry_time`: same idea,
with seconds.

**The step size is part of the design.** One cent for money, one for quantities, one second for time. Testing
$40 and $60 says nothing about $50.

## Decision tables: when rules combine

Shipping depends on two things at once. Write out the combinations:

| Free-shipping coupon | Subtotal after discount | Shipping |
| -------------------- | ----------------------- | -------- |
| no                   | below $50               | $5.99    |
| no                   | $50 or more             | free     |
| yes                  | below $50               | free     |
| yes                  | $50 or more             | free     |

A table shows gaps that sentences hide. This one raises a question: is the limit checked before or after the
discount? That is not a testing question. It is a question for the product owner, and asking it **before**
the code is written is the cheapest bug you will ever fix. The answer here is "after", and it has its own test:
`Free_shipping_is_decided_after_the_discount`.

## State diagrams: when history matters

An order moves through states, and only some moves are allowed:

```mermaid
stateDiagram-v2
    [*] --> Pending: customer pays
    Pending --> Paid: approved
    Pending --> PaymentFailed: declined
    Pending --> PaymentInReview: no answer
    PaymentInReview --> Paid: provider says yes
    PaymentInReview --> PaymentFailed: provider says no
    Paid --> [*]
    PaymentFailed --> [*]
```

Test each arrow. Then test the arrows that do **not** exist, such as Paid to PaymentFailed. `OrderStatusTests`
lists all 12 pairs: 5 allowed, 7 forbidden. The forbidden ones find the expensive bugs.

## From a requirement to tests

The story says: _"Customers can use a coupon."_ That is not testable yet. Ask until it is:

| Question                                              | Answer here                                       |
| ----------------------------------------------------- | ------------------------------------------------- |
| Does it matter if I type `save10`?                    | No                                                |
| What if the code does not exist?                      | Say so, and show the price without discount       |
| Until when does it work?                              | Up to, but not including, the expiry moment       |
| Can a $20 coupon make a $15 cart cost less than zero? | No, the discount stops at $15                     |
| Is the minimum checked before the discount?           | Yes                                               |
| What if the coupon expires while I am paying?         | The total changes, so the customer is asked again |

Each answer is a test. This conversation, held before anyone writes code, often finds more problems than all the
automation after it.

## Try it

The requirement: _"A product review has a rating and an optional text of at most 500 characters. Customers can
only review products they bought."_

Write the questions you would ask, then the list of tests. Aim for at least 12. A sample answer is at the end of
[exercises/answers.md](../exercises/answers.md).

Next: [Unit tests](03-unit-tests.md)
