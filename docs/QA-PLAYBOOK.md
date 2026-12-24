# The QA playbook

Everything in this repository, in the order you should learn it, and then in the order you should build it at your
own company. Follow it from top to bottom. You need no QA experience.

**How to use it**

- **Part 1** is a course: ten steps, each with something to read, something to do, and a check that tells you whether
  you are ready for the next one. Do not rush: a step is done when you pass its check.
- **Part 2** has the patterns to take with you, with code to start from.
- **Part 3** is the plan for your own shop.
- **Part 4** has checklists for daily use. Print them.

Stuck for more than an hour? Ask someone, and write down what was missing here.

## The whole idea on one page

A change goes around this circle. Your work is in every step, and bugs that escape come back as tests:

```mermaid
flowchart TD
    idea(["Idea or story"]) --> ask["Ask questions, list the risks<br/><b>lessons 1 and 2</b>"]
    ask --> build["Code and tests together<br/><b>lessons 3 to 6</b>"]
    build --> ci{{"Pull request: is CI green?<br/><b>lessons 7 to 9</b>"}}
    ci -- no --> build
    ci -- yes --> staging{{"Staging: smoke tests green,<br/>nothing found by hand?"}}
    staging -- no --> build
    staging -- yes --> live["Live: smoke tests,<br/>then keep watching<br/><b>lesson 8</b>"]
    live --> bug["A customer finds a bug<br/><b>lessons 10 and 13</b>"]
    bug --> red["Write a test that is red"]
    red --> build
    class live good
    class bug,red bad

    classDef good fill:#dff3e4,stroke:#1d7a3e,color:#0b3018
    classDef bad fill:#fde2e0,stroke:#b3261e,color:#3b0906
```

1. **Your job is fast, honest feedback**: is this change safe to give to customers?
2. **You cannot test everything, so choose by risk.** Money, customer data and "can they buy?" come first.
3. **Put each test at the lowest level that can catch the bug.** Lower is faster and points closer to the cause.
4. **A test must be able to fail.** Break the product on purpose and see it turn red. Otherwise you know nothing.
5. **Every test makes its own data** and depends on no other test.
6. **Ask the seven questions**: twice? at the same time? no answer? changed in between? strange input? someone else's?
   exactly the limit?
7. **Every bug becomes a test** before it is fixed.
8. **Red means stop.** The moment people ignore a red run, all your work is worth nothing.

---

# Part 1: The course

## Step 1. Run the shop and break it by hand

**Do**: follow [lesson 0](00-setup.md). Buy something with each of the three test cards. Then spend 30 minutes trying to
break the checkout, and write down what you tried.

**Check**: you can explain what the customer sees when a card is declined, and when the bank does not answer. Why are
those two different?

## Step 2. Learn to think in risks

**Read**: [lesson 1](01-what-qa-is.md).
**Do**: make a risk table with ten rows for a shop you use yourself.

**Check**: you can name something you would deliberately _not_ test, and defend it.

## Step 3. Design tests without code

**Read**: [lesson 2](02-designing-tests.md).
**Do**: the product review exercise at the end, on paper.

**Check**: for "free shipping from $50" you say 49.99, 50.00 and 50.01 without thinking.

## Step 4. Unit tests

**Read**: [lesson 3](03-unit-tests.md), next to `PriceCalculator.cs` and its tests.
**Do**: bugs 01, 02 and 03. For each one, also run the anti-pattern tests and see them stay green.

```bash
npm run bug start 01
npm run test:unit                               # red: read the message
dotnet test --project tests/Shop.AntiPatterns   # green: why?
npm run bug stop
```

**Check**: you can explain why 100% coverage can mean nothing, and what mutation testing adds.

## Step 5. Integration tests

**Read**: [lesson 4](04-integration-tests.md), next to `CheckoutService.cs`. This is the most important lesson. Take your
time.
**Do**: bugs 05, 06, 07, 08 and 12, then 04.

**Check**: draw the picture of Anna and Ben buying the last item, from memory. Then explain why a timeout is not a "no".

## Step 6. Angular tests

**Read**: [lesson 5](05-angular-tests.md).
**Do**: bugs 09 and 10. Then exercise A: write the missing tests for the sign-in page.

**Check**: your tests still pass after renaming a private method in the component.

## Step 7. Playwright

**Read**: [lesson 6](06-playwright.md).
**Do**: bug 11. Run a test with `npm run ui -w tests/e2e` and step through it. Break a test on purpose, then find the
cause using only the trace.

**Check**: you can name three things that do _not_ deserve an E2E test, and say where they belong.

## Step 8. Suites and CI/CD

**Read**: [lesson 7](07-suites-and-strategy.md) and [lesson 8](08-ci-cd.md), next to `.github/workflows/ci.yml`.
**Do**: push the repository to your own GitHub. Protect `main` with `ci-gate`. Open a pull request with a planted bug, and
watch it being refused.

**Check**: explain what would happen if you marked `e2e` as required instead of `ci-gate`, and then renamed the job.

## Step 9. Flaky tests, bugs and fixes

**Read**: [lesson 9](09-flaky-tests.md), [lesson 10](10-bugs.md) and [lesson 13](13-day-to-day.md).
**Do**: put the old code of lesson 13 back and see three tests turn red. Then write three real bug reports for bugs from
the hunt. Give one to a developer who does not know this project, and ask them to reproduce it. Do not help.

**Check**: they managed within two minutes. And you can explain why the bug in lesson 13 did not get a browser test.

## Step 10. The final exam

**Read**: [lesson 11](11-repo-for-humans-and-agents.md).
**Do**: exercises B, C and D in [exercises/README.md](../exercises/README.md). D is the real one: from one vague sentence to
questions, test plan, code, tests and a green pull request.

**Check**: plant a bug in your own feature. Do your own tests catch it? Let somebody else try too.

---

# Part 2: Patterns to take with you

Each one solves a problem your company's shop has as well.

| Problem                                | Pattern                                         | Live example                                        |
| -------------------------------------- | ----------------------------------------------- | --------------------------------------------------- |
| Rules are tangled up with the database | Pure calculation class                          | `Shop.Domain/Pricing/PriceCalculator.cs`            |
| Code depends on the date               | Pass in `TimeProvider`                          | `Coupon_stops_working_at_its_expiry_time`           |
| Tests disturb each other               | Own data for every test                         | `Infrastructure/ShopApi.cs`, `shop-admin.ts`        |
| Only fails when it is busy             | Real database and `Task.WhenAll`                | `ConcurrencyTests.cs`                               |
| Customers pay twice                    | Idempotency key and a unique index              | `CheckoutService.cs`, `IdempotencyTests.cs`         |
| Someone else's service is down         | Fake server that misbehaves on demand           | `HttpPaymentGatewayTests.cs`                        |
| API and website drift apart            | Contract file in Git, generated types           | `contracts/openapi.json`, `ContractTests.cs`        |
| Browser tests are slow to set up       | Prepare through the API, check through the page | `tests/e2e/fixtures/test.ts`                        |
| "It worked on my machine"              | Test the container that you ship                | `image` and `e2e` in `ci.yml`                       |
| Test settings end up in production     | Refuse to start                                 | `Refuses_to_start_in_production_with_test_settings` |
| Are the tests any good?                | Mutation tests and planted bugs                 | `npm run test:mutation`, `npm run bug verify`       |

## Templates

**Limits (C#)**

```csharp
[Theory]
[InlineData(/* just below */)]
[InlineData(/* exactly on  */)]
[InlineData(/* just above  */)]
public void Rule_in_plain_words(/* input, expected */) { }
```

**Two at the same time (C#)**

```csharp
var product = await api.CreateProductAsync(stock: 5);
var shoppers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => api.CreateShopperAsync()));

var responses = await Task.WhenAll(shoppers.Select(shopper => shopper.BuyAsync(product)));

Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
Assert.Equal(0, await api.StockOfAsync(product));   // look at the effect, not only at the answers
```

**Someone else's data (C#): for every endpoint with an id**

```csharp
var order = await (await alice.BuyAsync(product)).ReadAsync<OrderResponse>();

var response = await mallory.GetAsync($"/api/orders/{order.Id}");

await response.AssertProblemAsync(HttpStatusCode.NotFound, "order_not_found");
```

**A page that loads data (Angular)**: one test each for loading, data, empty, and error with a way out.

**A journey (Playwright)**

```ts
test('what the customer achieves', async ({ page, catalog, cart, checkout, admin, customer }) => {
  const product = await admin.createProduct({ stock: 3 }); // prepare through the API
  await catalog.open(); //                                    act as a customer
  await catalog.addToCart(product.name);
  // ...
  await expect(page.getByRole('heading', { name: 'Thank you for your order' })).toBeVisible();
  expect(await admin.stockOf(product)).toBe(2); //            check the real effect
});
```

**The connection breaks after the server has done its work (Playwright)**

```ts
await page.route(
  '/api/orders',
  async (route) => {
    await route.fetch(); //                      the server receives and handles it
    await route.abort('connectionreset'); //     the browser never hears back
  },
  { times: 1 },
);
```

## System design questions a QA engineer asks

You do not have to design the system. You do have to ask these questions before it is built, because each unanswered one
is a bug later.

| Topic              | Ask                                                                                                 |
| ------------------ | --------------------------------------------------------------------------------------------------- |
| Money              | Who calculates the price? (Only the server.) How is it rounded? What if it changes during checkout? |
| Doing things twice | What happens when this request arrives twice? At the same moment?                                   |
| Shared things      | Two people want the last one. Who wins, and what does the other one see?                            |
| Other systems      | What if it is slow, down, or answers with nonsense? What do we tell the customer meanwhile?         |
| Half done          | The server crashes between step 2 and step 3. Who cleans up, and when?                              |
| Access             | Who may see this? Where is that checked, on the server?                                             |
| Changes            | Old and new version run side by side during a deployment. Does the database suit both?              |
| Noticing           | How will we know, within minutes, that this is broken in production?                                |

## What to do and what to avoid

| Do                                            | Avoid                             | Because                             |
| --------------------------------------------- | --------------------------------- | ----------------------------------- |
| Write the expected number                     | Calculate it in the test          | It repeats the code's mistake       |
| Real database in a container                  | In-memory database                | It has no locks, constraints or SQL |
| Fake what you do not own                      | Mock your own classes everywhere  | You end up testing the mocks        |
| Find things by role and label                 | CSS paths                         | Designs change, meaning does not    |
| Wait for a condition                          | Wait for two seconds              | Too long and too short at once      |
| Check that it was there, then that it is gone | Only check that it is gone        | Maybe it was never there            |
| One retry, reported as flaky                  | Three silent retries              | Real problems disappear             |
| Try every new check with a real problem       | Trust a check because it is green | Some checks cannot fail             |

Some of these are not theory. While this repository was being built, we had a test that proved nothing (lesson 4), a CI
check that could not fail (lesson 8), and a test that only failed on a busy machine (lesson 9). Each lesson tells how it
was found.

---

# Part 3: Your own shop

The full version is in [lesson 12](12-at-your-company.md). In short:

| When          | What                                                                       | Done when                                                |
| ------------- | -------------------------------------------------------------------------- | -------------------------------------------------------- |
| Weeks 1 and 2 | Look and listen. Last six months of bugs. Risk table with the team         | The team agrees on the top five risks                    |
| Week 3        | One smoke test, in CI, on every pull request                               | It blocked a broken merge, even if you broke it yourself |
| Week 4        | Tidy up: one command per kind of test, versions pinned, README correct     | A new colleague runs all tests within an hour            |
| Month 2       | E2E "can buy", and the four tests every shop needs                         | You found at least one real bug                          |
| Month 3       | Unit tests for prices. Smoke after each deployment. Nightly run            | Releases need no manual click list                       |
| Always        | Every bug gets a test first. Flaky tests are fixed or removed the same day | Bugs found by customers go down                          |

**What to copy straight from this repository**: `.github/actions/setup`, the shape of `ci.yml` with its `ci-gate`,
`playwright.config.ts`, the ESLint rules for tests, `ShopApi.cs`, `ApiProblem.cs`, the bug report form.

**What not to copy**: the folder names, the price rules, this exact number of tests. They fit this shop, not yours.

**Known gaps here**, so that you do not mistake them for good practice: there is no job that cleans up orders stuck in
`Pending`, no limit on login attempts, no load tests, no monitoring, and no real deployment. A real shop needs all five.

---

# Part 4: Checklists

## Before a feature is built

- [ ] I can say in one sentence what the customer gets
- [ ] Every "it depends" has an answer from the product owner
- [ ] Limits are exact: is the limit itself in or out?
- [ ] I asked the seven questions: twice, at the same time, no answer, changed in between, strange input, someone else's, the limit
- [ ] We know how we will notice if it breaks in production

## Reviewing a test

- [ ] The name says what is broken when it fails
- [ ] I know which bug would turn it red, and I have seen it red
- [ ] Expected values are written out, not calculated
- [ ] It makes its own data and passes alone, in any order, and twice in a row
- [ ] No fixed waits, no real clock, no conditions
- [ ] A lower level could not catch this just as well

## When a bug comes in

- [ ] If customers are losing money or data now, we rolled back first
- [ ] I can reproduce it with the fewest possible steps
- [ ] I know which layer is wrong, and so where the test belongs
- [ ] There is a test that fails because of it

## When a fix is ready

- [ ] The regression test is in the same pull request, at the lowest level that shows the bug
- [ ] I saw it fail without the fix
- [ ] I repeated the original steps by hand, and the cases next to them
- [ ] I looked for the same mistake elsewhere

## Before merging

- [ ] The riskiest part of the change has a test
- [ ] I tried the change by hand once, including one thing that should fail
- [ ] CI is green, without "just run it again"

## After deploying

- [ ] Smoke tests are green on production
- [ ] Errors and completed orders look normal after 15 minutes
- [ ] Everyone knows how to roll back

## When a test turns red

1. Read the name and the message. Do not run it again yet.
2. Open the evidence: trace, screenshot, log.
3. Decide: is the product wrong, the test wrong, or the environment wrong?
4. Product: report or fix it. The test did its job.
5. Test: fix the cause and say what it was in the commit.
6. Environment: fix it so that it cannot happen again. "CI was acting up" is not a cause.

---

You are ready to work on your own when you catch yourself asking "what if this arrives twice?" in a meeting where nobody
mentioned testing. The tools will change. That question will not.
