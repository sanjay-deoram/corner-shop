# 5. Angular tests

Read alongside: `src/web/src/app/checkout/checkout-page.ts` and `checkout-page.spec.ts`

These tests run with Vitest, which Angular uses by default. They render one page in a simulated browser (jsdom)
and answer its network requests by hand. That makes them fast, and lets you create situations that are hard to
produce with a real server: loading, failing, answering strangely.

## Test what the customer sees

```ts
const { user, http } = await renderPage(CatalogPage);
http.expectOne(isProductRequest).flush(null, { status: 503, statusText: 'Unavailable' });

await user.click(await screen.findByRole('button', { name: 'Try again' }));
```

The test finds the button by its role and its name, as a person or a screen reader would. It does not call
`component.products.reload()`, and it does not know that method exists. So a developer can rewrite the component,
and the test only fails if customers would notice.

If you cannot find an element by role or label, that is usually a real problem: a screen reader cannot find it
either. Fix the page, not the test. `data-testid` is the last resort, for things without a natural name.

## Four states for every page that loads data

```mermaid
flowchart LR
    open(["Page opens"]) --> loading["Loading"]
    loading -- products arrive --> data["Data"]
    loading -- nothing found --> empty["Empty"]
    loading -- server fails --> error["Error"]
    error -- Try again --> loading
```

| State   | Question                                           | Test in `catalog-page.spec.ts`                         |
| ------- | -------------------------------------------------- | ------------------------------------------------------ |
| Loading | Does the customer see that something is happening? | `shows that it is loading, then the products`          |
| Data    | Is it shown correctly?                             | the same test                                          |
| Empty   | Is "nothing found" explained?                      | `explains an empty search result`                      |
| Error   | Is there a way out?                                | `offers to try again when loading fails, and recovers` |

Developers build the second one. Testers ask about the other three.

## State without a page

`cart.spec.ts` tests the `Cart` service directly, because its rules (at most 10, survives a reload) do not need a
page. Look at the test for broken saved carts. Whatever is in `localStorage` may be years old or edited by hand,
and a bad value there would break the site for that customer on **every** visit.

## Small things that matter

- **Double-click.** Disabling the button is not enough, because a second click can arrive before the screen
  updates. The code checks a flag as well, and `sends one order when the button is double-clicked` proves it.
- **`user.click`, not `element.click()`.** `user-event` behaves like a person: it will not click a disabled button.
- **Wait for something, never for some time.** `findBy...` and `vi.waitFor` retry until it is true.
- **Leave nothing behind.** `localStorage.clear()` runs before each test, or one test's cart ends up in the next.

## What these tests cannot see

jsdom has no layout and no CSS. An invisible layer over the whole page swallows every click in a real browser, and
all 40 of these tests still pass. That is bug 11, and it is why the next level exists.

The contract is another blind spot: here **you** invent the server's answers. If you invent a field that does not
exist, the test passes and the site is broken. Using the generated types for test data (`aProduct()`, `aPrice()`)
prevents most of that.

## How not to do it

| Bad habit                              | What goes wrong                                                 |
| -------------------------------------- | --------------------------------------------------------------- |
| `expect(component).toBeTruthy()`       | Angular generates this test. It proves almost nothing           |
| Read private fields of the component   | Breaks with every refactoring                                   |
| Snapshot the whole HTML                | Fails on every change, so people press "update" without looking |
| Find elements by CSS class             | Breaks when the design changes                                  |
| Mock child components without a reason | Hides the mistakes between parent and child                     |

## Try it

1. Bugs 09 and 10.
2. `SignInPage` has no component tests, on purpose. Write them. See exercise A in
   [exercises/README.md](../exercises/README.md).

Next: [Playwright](06-playwright.md)
