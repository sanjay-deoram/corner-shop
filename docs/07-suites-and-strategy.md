# 7. Suites and strategy

You can now write tests at four levels. This lesson is about **where** each test goes and **when** it runs.

## The lowest level that can catch it

| Level       | Here      | Time       | Proves                             | Cannot see                         |
| ----------- | --------- | ---------- | ---------------------------------- | ---------------------------------- |
| Unit        | 252 tests | about 1 s  | Business rules                     | Database, HTTP, screen             |
| Angular     | 40 tests  | about 2 s  | What a page does in each situation | CSS, layout, the real API          |
| Integration | 60 tests  | about 10 s | API, SQL, security, contract       | The website                        |
| E2E         | 18 tests  | about 20 s | Everything together                | Rare combinations, too slow for it |

Put each test at the lowest level that can catch the bug. A low test is faster, fails for fewer reasons, and points
closer to the mistake.

Each level starts at a different door of the shop:

```mermaid
flowchart LR
    e2e(["E2E"]) -.-> web
    angular(["Angular"]) -.-> web
    integration(["Integration"]) -.-> api
    unit(["Unit"]) -.-> rules
    web["Website"] --> api["API"]
    api --> rules["Business<br/>rules"]
    api --> db[("Database")]
    api --> pay["Payment<br/>provider"]
```

E2E tests go all the way through. Angular tests stop at the website, because the API's answers are made up. Integration
tests start at the API and use a real database. Unit tests see only the rules. The payment provider is a stand-in at every
level, because nobody wants to pay for a test run.

To find the right level for a new test, start at the top and follow the arrows:

```mermaid
flowchart TD
    care{{"Would anybody care<br/>if it broke?"}} -- no --> none["No test"]
    care -- yes --> rule{{"Is it a rule or a calculation?"}}
    rule -- yes --> unit["Unit test"]
    rule -- no --> page{{"Is it what one page<br/>shows or does?"}}
    page -- yes --> angular["Angular test"]
    page -- no --> server{{"Does it need the database,<br/>login or another system?"}}
    server -- yes --> integration["Integration test"]
    server -- "no, it only goes wrong when<br/>everything works together" --> e2e["E2E test"]
```

One exception: the few journeys that would stop customers from buying get an E2E test as well.

The well-known drawing is a pyramid: many unit tests, some integration, few E2E. The exact shape is not the point.
A shop with little logic and much data needs more integration tests. What you want to avoid is the upside-down
pyramid: hundreds of browser tests, an hour of waiting, always something red, and nobody looking anymore.

## One risk, several levels

Paying twice is so expensive that we test it three times, each time asking something different:

| Level       | Question                                                          |
| ----------- | ----------------------------------------------------------------- |
| Angular     | Does the page send the same key when the customer tries again?    |
| Integration | Does the API recognise the key, even with eight requests at once? |
| E2E         | Does it work when the connection really breaks in between?        |

For the remove button in the cart, one level is enough. Overlap is something you spend on purpose.

## Smoke tests

A smoke test answers one question after a deployment: **is the shop up and wired together?** The rules in
`tests/e2e/specs/smoke.spec.ts` are stricter than for other tests, because it also runs in production:

- **It only reads.** No orders, no accounts, no admin login.
- **It assumes nothing about the data.** It searches for the first product it sees, not for "Stoneware Mug".
- **It is quick**: five checks, a few seconds.
- **It is trusted.** If it fails, you roll back. A smoke test that sometimes fails for no reason is useless.

```bash
E2E_BASE_URL=https://staging.example.com npm run test:smoke
```

(In PowerShell: `$env:E2E_BASE_URL='https://staging.example.com'; npm run test:smoke`)

## Regression tests

A regression suite is not a separate folder of old tests. It is **everything CI runs**. It grows by one habit:

> For every bug found, first write a test that fails because of it. Then fix it.

Seeing it fail matters. A test you have never seen red might not test anything.

Suites also need pruning. Delete a test when the feature is gone, when a lower level covers the same thing, or when
nobody can say what it protects.

## What runs when

```mermaid
flowchart LR
    code["Coding<br/><b>unit, Angular</b>"] --> pr["Pull request<br/><b>everything,<br/>one browser</b>"]
    pr --> deploy["Deployment<br/><b>smoke</b>"]
    deploy --> night["Every night<br/><b>all browsers,<br/>slow checks</b>"]
```

| Moment             | What                                                                         | Budget     |
| ------------------ | ---------------------------------------------------------------------------- | ---------- |
| While coding       | Unit and Angular tests                                                       | Seconds    |
| Every pull request | Lint, unit, Angular, integration, E2E in Chromium                            | 10 minutes |
| After deployment   | Smoke                                                                        | 1 minute   |
| Every night        | All browsers, five rounds, mutation tests, planted bugs, vulnerable packages | An hour    |

Ten minutes is not a law of nature, but people switch to another task while they wait, and then the feedback comes
too late to be useful. When it takes longer: run jobs side by side, move tests down a level, and only then split
Playwright over several machines (`--shard=1/4`).

## What stays manual

- **Exploratory testing** of each new feature. Take 45 minutes and one question: "how can a customer lose their
  cart?" Write down what you tried. Every surprise becomes a bug report or a test.
- **Does it make sense?** No tool notices that an error message is confusing.

Repeating the same click list by hand before each release is the part to automate.

## Not in this repository

| Topic             | When you need it                                                 | Start with                                    |
| ----------------- | ---------------------------------------------------------------- | --------------------------------------------- |
| Load testing      | Before a sale or launch: how many customers until it slows down? | k6, against staging                           |
| Security scanning | When you handle personal data, so always                         | GitHub code scanning, OWASP ZAP               |
| Visual comparison | When design mistakes are expensive                               | Playwright `toHaveScreenshot`, on a few pages |
| Monitoring        | From day one: customers find what tests do not                   | Alerts on failed checkouts                    |

Next: [CI/CD](08-ci-cd.md)
