# 6. End-to-end tests with Playwright

Read alongside: `tests/e2e`

Playwright drives a real browser against the real shop. This is the only level that proves everything works
**together**, and it is the slowest and the most work to maintain. So there are few of these tests, and each one
is worth it.

## What deserves an E2E test

- **Journeys that make money.** `a new visitor can buy something`: search, cart, coupon, account, pay.
- **Things that need a real browser.** The back button, reopening a tab, an accessibility scan.
- **Failures that cross every layer.** `losing the connection after paying does not buy twice`: the order reaches
  the server, the answer is thrown away, and the customer presses Pay again.

There is no E2E test for "coupon expired". A unit test covers the rule and a component test covers the message.
Before you add one here, ask: **could a faster test catch this?**

## Three building blocks

```mermaid
flowchart LR
    spec["Spec<br/>the customer's story,<br/>and every expect"]
    fixtures["Fixtures<br/>product, customer"]
    pages["Page objects<br/>where things are"]
    spec -- "I need..." --> fixtures
    spec -- "I do..." --> pages
    fixtures -- "fast, through the API" --> shop["The shop"]
    pages -- "in the browser" --> shop
```

**Fixtures** (`fixtures/test.ts`) prepare things. A test names what it needs and gets it:

```ts
test('a declined card can be replaced', async ({ page, catalog, cart, checkout, admin }) => {
  const product = await admin.createProduct({ stock: 3 });
```

**Page objects** (`pages/`) know how to find things on a page. If the search button changes, you fix one file.
They do not decide what is correct: `expect` belongs in the test, where the reader looks for it.

**Specs** (`specs/`) read like the story of a customer.

## Fast and independent

- **Prepare through the API, check through the page.** `admin.createProduct()` takes milliseconds. Clicking
  through an admin screen takes seconds and fails for reasons unrelated to your test.
- **Sign in through the API**, except in the test about signing in. The `customer` fixture does this.
- **Every test has its own product and customer**, so tests run in parallel and in any order.

This works through the shop's normal admin API. Do not add secret "test only" endpoints to the product: sooner or
later one of them reaches production.

## Locators and waiting

```ts
await page.getByRole('button', { name: 'Apply' }).click(); // waits until it can be clicked
await expect(page.getByText('Coupon applied.')).toBeVisible(); // retries until true, up to 5 seconds
```

Playwright already waits. That is why `waitForTimeout(2000)` is banned here by a lint rule: it is too long on a fast
day and too short on a slow one.

Preferred order: `getByRole`, `getByLabel`, `getByText`, `getByTestId`. CSS paths never.

**Always write `await`.** Without it, a check may never run. The lint rule `no-floating-promises` catches that,
and it is the most valuable lint rule in this repository.

## When a test fails

```bash
npm run report -w tests/e2e     # open the report, click the failed test, open the trace
npm run ui -w tests/e2e         # watch tests run, step by step
```

The **trace** is a recording: every click, the page before and after, network, console. In CI, download
`e2e-failure` from the run. Open the trace before you change anything. Guessing takes longer.

## Which browsers?

| When               | What                                                                        |
| ------------------ | --------------------------------------------------------------------------- |
| Every pull request | All tests in Chromium, critical ones on a phone-sized screen                |
| Every night        | Also critical ones in Firefox and WebKit (Safari's engine), five times each |

Most bugs are in your code, not in one browser. Running everything everywhere makes each pull request several times
slower and finds little. Check your own analytics: if half your customers use iPhones, move WebKit into the
pull request.

## How not to do it

```bash
npm run anti-patterns -w tests/e2e
```

Three green tests in `tests/e2e/anti-patterns`. One checks a button **that does not exist**. Read why it passes.

| Bad habit                                    | Do this                                |
| -------------------------------------------- | -------------------------------------- |
| `waitForTimeout`                             | `await expect(...)`                    |
| `ul > li:nth-child(2) > button`              | `getByRole('button', { name: '...' })` |
| `if (await x.isVisible())`                   | Create the situation, then expect it   |
| `expect(locator).toBeTruthy()`               | `await expect(locator).toBeVisible()`  |
| Test 2 needs what test 1 made                | Each test prepares its own data        |
| One test clicks through the whole site       | One journey per test                   |
| Every validation message tested in a browser | Component tests                        |

## Accessibility

`accessibility.spec.ts` scans the pages with axe. It finds problems a machine can see, such as poor contrast and
missing labels. It does not know whether the page makes sense. Once per feature, put your mouse away and use only
the keyboard.

## Try it

1. Bug 11.
2. Write a test: a customer removes the only product from the cart and sees that it is empty. Then decide whether
   it should stay here or become a component test, and why.

Next: [Suites and strategy](07-suites-and-strategy.md)
