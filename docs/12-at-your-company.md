# 12. At your company

Your company's shop is bigger, older and messier than this one. Do not copy this repository into it. Copy the
**order** in which you build things, and the patterns.

```mermaid
flowchart LR
    look["Weeks 1-2<br/><b>look and listen</b>"] --> thin["Weeks 3-4<br/><b>one smoke test,<br/>all the way into CI</b>"]
    thin --> risks["Months 2-3<br/><b>the big risks</b>"]
    risks --> always["From then on<br/><b>every bug<br/>gets a test</b>"]
```

## Weeks 1 and 2: look and listen

Write no automation yet. Find out:

- How does a change get to customers? Draw it, with every manual step and how long it takes.
- What broke in the last six months? Read bug reports, support tickets and refunds. This is your best source of tests.
- What are people afraid to touch? Ask each developer. The same three names will come up.
- Which tests exist, how long do they take, and does anyone trust them?

Then make a risk table like the one in [lesson 1](01-what-qa-is.md) and discuss it with a developer and the product
owner. Their corrections are the most valuable thing you get this month.

## Weeks 3 and 4: one thin line through everything

1. **One** smoke test: the home page loads and search works.
2. It runs in GitHub Actions on every pull request.
3. It produces a trace when it fails.
4. It is a required check.

This looks like very little. But it solves all the annoying problems (accounts, test data, secrets, permissions) while
the stakes are low. Ten tests that run on your laptop are worth less than one that blocks a broken merge.

## Months 2 and 3: the big risks

Add in this order, and stop when the risk no longer justifies the work:

1. E2E: a customer can buy something.
2. Integration: the four tests every shop needs ([lesson 4](04-integration-tests.md)): two buyers for one item, the same
   request twice, payment without an answer, someone else's order.
3. Unit: prices, discounts, taxes, shipping, especially the limits.
4. Smoke after every deployment, first staging, then production.
5. From now on: every bug gets a test first.

You will find real bugs in step 2. Be kind about it.

## Old code without tests

You will meet a 2,000-line class that calculates prices, reads the database and calls `DateTime.Now`. Do not start by
rewriting it.

1. **Record what it does now.** Feed it real examples and write down the results as tests, even if some look wrong.
   These are called characterization tests. They tell you when behaviour changes.
2. **Make one small opening.** Move only the calculation into its own class that takes numbers and returns numbers.
3. **Test that properly**, at the edges.
4. Do the next piece when someone has to change it anyway. Not before.

If integration tests are impossible at first (no Docker, a shared test database), start with what works and let every
test create its own customer and products. You can change the database later without touching the tests.

## Getting people along

- **Start with their pain**, not with your method. "Releases take two days of clicking" gets attention. "We need a test
  pyramid" does not.
- **Fix the slow or flaky thing they complain about first.** Then they will listen to the next idea.
- **Pair with a developer** on the first integration tests. They keep writing them if they helped to build it.
- **Never surprise anyone in public** with a bug in their code. Go to them first.
- **Say no with a reason.** "We can test every browser on every pull request. It adds 25 minutes. Last year two bugs were
  browser-specific. Shall we do it at night?"

## Measure a few things

| Number                                  | Good direction   | Why                             |
| --------------------------------------- | ---------------- | ------------------------------- |
| Bugs found by customers, per month      | Down             | The actual goal                 |
| Time from push to result                | Under 10 minutes | Slow feedback is ignored        |
| Share of runs that fail for no reason   | Near zero        | Trust                           |
| Deployments that need a fix or rollback | Down             | Shows whether releases are safe |

Do not report the number of tests or the coverage percentage as success. Both are easy to raise without helping a single
customer.

## Mistakes almost everyone makes

- Starting with 200 browser tests, because they look impressive. In three months they are all flaky.
- Building a framework before the first test. Write three tests, then see what they have in common.
- Becoming the only person who can fix the tests.
- Testing what is easy instead of what is risky.
- Saying "it passed the tests" when you mean "it works". Know what your tests do not cover, and say so.

Next: [Day to day](13-day-to-day.md)
