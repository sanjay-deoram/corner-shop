# 9. Flaky tests

A flaky test passes and fails without any change in the code. The damage is not the lost time. It is that people
learn to ignore red. After that, the whole suite is worth nothing.

## Usual causes

| Cause                           | How it looks                               | Fix                              |
| ------------------------------- | ------------------------------------------ | -------------------------------- |
| Not waiting for the right thing | Fails on slow machines, in CI              | `await expect(...)`, `findBy...` |
| Shared data                     | Passes alone, fails together               | Every test makes its own data    |
| Order of tests                  | Fails when run in another order            | No test may depend on another    |
| Real clock                      | Fails at midnight, at the end of the month | `TimeProvider`                   |
| Random order from the database  | List items swap places                     | Sort by something unique         |
| Someone else's server           | Fails when they are slow                   | Fake it                          |
| **A real bug**                  | Any of the above                           | Fix the product                  |

Do not skip the last row. A test that fails once in fifty runs may have found something that happens to one in fifty
customers. In our catalogue, two products with the same name could switch between pages 1 and 2. A tester might call
that a flaky test. A customer would call it a missing product. The fix is in the query (`ThenBy(p => p.Id)`), not in
the test.

## A flaky test we made ourselves

While building this repository, `Approved_charge_returns_the_provider_reference` failed once in dozens of runs. The
clue was the duration: 853 ms. All tests of the payment gateway shared one HTTP client with a timeout of 500 ms, chosen
so that the _timeout_ test would be quick. On a busy machine the normal, approved payment needed longer than that, and
the gateway correctly answered "unknown".

The tempting fix is 1,000 ms instead of 500: rarer, but still there, and harder to find. The real fix was to
give the clients 30 seconds, and only the timeout test 200 ms. Then we ran several copies of the suite side by side to
check it under load.

**When time decides whether a test passes, make the difference between "fast" and "slow" enormous.**

## What to do

```mermaid
flowchart TD
    red(["Red, then green,<br/>without a change"]) --> time{{"Time to look into it today?"}}
    time -- no --> quarantine["Out of the required run,<br/>with an owner and a date"]
    quarantine -- on that date --> repeat
    time -- yes --> repeat["Run it 20 times, no retries"]
    repeat -- sometimes red --> compare["Compare a red trace<br/>with a green one"]
    compare --> cause{{"Whose fault?"}}
    cause -- the test --> fixtest["Fix the cause,<br/>not the waiting time"]
    cause -- the shop --> bug["A real bug: fix the shop"]
    fixtest --> again["Run it 20 times again"]
    bug --> again
    again -- always green --> done["Back in the required run"]
```

1. **Reproduce it.** Many rounds, no retries:

   ```bash
   npm run e2e -w tests/e2e -- --repeat-each=20 --retries=0 --grep "name of the test"
   ```

2. **Look at the evidence.** Compare the trace of a failed and a passed run. Where do they start to differ?
3. **Say why it happens.** "I added a wait and it seems better" is not a cause.
4. **Fix the cause**, then run step 1 again.

No time today? Take it out of the required run the **same day**, open an issue with an owner and a date, and link
the issue in the code. A test in quarantine without a date is a deleted test that still costs time.

## How this repository prevents it

- Lint rules forbid fixed waits, forgotten `await`s and conditions in tests.
- Every test has its own products and customers.
- The nightly run repeats the browser tests five times without retries, so we find flaky tests before our colleagues
  do.

Next: [Bugs](10-bugs.md)
