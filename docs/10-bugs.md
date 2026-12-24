# 10. Bugs: finding, reporting, preventing

## A report people act on

A developer should be able to see the bug within two minutes, without asking you anything.

> **Shipping is charged on a cart of exactly $50.00**
>
> **Steps** (start with an empty cart)
>
> 1. Add a product of $50.00
> 2. Open the cart
>
> **Expected**: shipping is free. The banner says "free from $50".
> **Actual**: shipping is $5.99. At $50.01 it is free.
>
> **Where**: production, every browser, signed in or not. Since the release of 3 March.
> **Impact**: customers pay too much. About 40 orders last week, according to the database.

What makes it good: the title alone says what is wrong. The steps are complete. "Expected" has a **source**. And the
reporter already tried $50.01, which practically points at the line of code.

Compare: _"Shipping doesn't work!!! Please fix ASAP."_

`.github/ISSUE_TEMPLATE/bug_report.yml` asks for these things. API errors contain a `traceId`: include it, and a
developer can find the exact request in the logs. Never put customer data in a report.

## Severity and priority

**Severity** is how bad it is. **Priority** is how soon we fix it. A typo in the company name on the home page is
harmless but urgent. A crash in a report that runs once a year is serious but can wait. You judge severity. The product
owner decides priority, using your judgement.

## Hunting: from report to cause

1. **Reproduce it.** If you cannot, find out what is different: data, browser, time, account.
2. **Make it smaller.** Remove steps until nothing can be removed.
3. **Find the edge.** At $49.99? At $50.01? The pattern usually tells you the cause.
4. **Find the layer.** Look at the network tab. Is the API's answer wrong, or does the page show a right answer wrongly?
5. **Write the failing test**, at the lowest level that shows it.
6. Fix it, or hand it over with the test. See it turn green.

Step 4 decides nearly everything that follows:

```mermaid
flowchart TD
    see(["Something looks wrong"]) --> net{"Network tab: is the<br/>API's answer correct?"}
    net -- no --> rule{"Is one rule or<br/>calculation wrong?"}
    rule -- yes --> unit["Unit test"]
    rule -- no --> integration["Integration test"]
    net -- yes --> page{"Is the page's text<br/>or behaviour wrong?"}
    page -- yes --> angular["Angular test"]
    page -- "no, it is layout<br/>or the browser" --> e2e["E2E test"]
```

## After a bug reached customers

Ask "**how could this get through?**", not "who did it?". Usually it is one of these:

- Nobody thought of this case. Add it to your list of questions for next time.
- We had a test, but it could not fail. Read [lesson 3](03-unit-tests.md) again, together.
- The requirement was unclear. Ask earlier.
- We knew, and accepted the risk. That can be fine. Was it still the right choice?

Then look for relatives. A missing owner check on orders? Check invoices, addresses and returns today.

[Lesson 13](13-day-to-day.md) follows one real bug from the report to the regression test.

## Try it

The bug hunt in [exercises/README.md](../exercises/README.md). Write a real report for at least three of them.

Next: [A repository for humans and agents](11-repo-for-humans-and-agents.md)
