# Exercises

## The bug hunt

Twelve real bugs, each described the way a customer or colleague would report it.

```bash
npm run bug list         # the reports
npm run bug start 04     # plant one
npm run bug stop         # remove it again
```

For each bug:

1. **Reproduce it by hand** in the running shop. Restart the API after planting a C# bug. For some you need two
   browsers, or cannot do it by hand at all. Knowing which is part of the exercise.
2. **Say which level** should catch it, and why.
3. **Run that suite.** Read only the name and the message of the failing test. Is that enough to find the cause?
4. **Find the line.** Do not look in `exercises/bugs`: that is the answer.
5. `npm run bug stop`, then compare with [answers.md](answers.md).

A good order: 10, 01, 02, 03, 08, 05, 06, 09, 12, 07, 11, 04.

`npm run bug verify` plants all twelve and proves that the test suite catches each one. It takes a few minutes, and it
runs every night in CI. It is a test of the tests.

## Writing exercises

**A. Component tests for signing in.** `src/web/src/app/auth/sign-in-page.ts` has none. Write
`sign-in-page.spec.ts` next to it. Think about: a wrong password, an email that is already taken, a server that is down,
returning to where the customer came from, and switching between signing in and creating an account. Compare with
[solutions/sign-in-page.spec.ts](solutions/sign-in-page.spec.ts).

**B. Holes in the net.** Change something in `src/api` that would hurt a customer, without any test turning red. When you
find something, write the missing test. Hint: look at how the session cookie is set in `Program.cs`.

**C. The order that got stuck.** Read `CheckoutService.cs` and find out what happens if the server crashes after the
stock was reserved and before the payment was recorded. We know about this and accepted it for this demo. Write the bug
report, and suggest how a real shop should handle it. The answer is in [answers.md](answers.md).

**D. A new feature.** The story: _"Customers can cancel their order within 30 minutes."_ That is all the product owner
wrote. Deliver, in this order:

1. your questions
2. the states and moves an order now has
3. a test list, with the level for each test
4. the tests and the feature itself, in a pull request on your own GitHub

A sample for 1 to 3 is in [answers.md](answers.md).
