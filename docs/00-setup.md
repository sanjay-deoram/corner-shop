# 0. Setup and tour

Goal: the shop runs on your machine and you have seen every kind of test pass once.

## Install

| Tool           | Version | Check with         |
| -------------- | ------- | ------------------ |
| .NET SDK       | 11      | `dotnet --version` |
| Node           | 26      | `node --version`   |
| Docker Desktop | current | `docker info`      |
| Git            | current | `git --version`    |

Then, in the root of this repository:

```bash
npm ci                              # exact versions from package-lock.json
npx playwright install chromium     # the browser Playwright drives
npm run help                        # every command you need, on one screen
```

## Run the shop

Use three terminals, in this order:

```bash
npm run db          # PostgreSQL in Docker
npm run dev:api     # creates the tables and demo data, then serves http://localhost:5080
npm run dev:web     # the website on http://localhost:4200
```

Buy something. Use coupon `SAVE10`. Then pay with each of the three test cards and see what happens. You
cannot test a product you have never used, so do this properly before reading on.

## Run the tests

```bash
npm run test:unit          # about 1 second
npm run test:web           # a few seconds
npm run test:integration   # about 10 seconds, starts its own database in Docker
npm run test:e2e           # about 20 seconds, starts the shop if it is not running
```

End-to-end tests leave products called `E2E ...` in your local database. `npm run db:reset` clears them.

## What is where

```mermaid
flowchart LR
    customer(["Customer"]) --> web["Angular website"]
    web -- "asks for prices, sends orders" --> api["API"]
    api --> rules["Business rules"]
    api --> db[("PostgreSQL")]
    api --> pay["Payment provider<br/>(another company)"]
```

On your machine the payment provider is replaced by a simple stand-in. Everything else is real.

```text
src/api/Shop.Domain       business rules: prices, coupons, order status. No database, no HTTP.
src/api/Shop.Api          HTTP endpoints, database, payment provider
src/web                   the Angular website
contracts/openapi.json    the agreement between API and website
tests/Shop.UnitTests      tests for Shop.Domain
tests/Shop.IntegrationTests   tests for Shop.Api, with a real PostgreSQL
src/web/src/**/*.spec.ts  tests for Angular, next to the code they test
tests/e2e                 Playwright tests for the whole shop
tests/Shop.AntiPatterns   bad C# tests, on purpose. tests/e2e/anti-patterns has the browser ones.
exercises                 12 bugs to hunt, plus writing exercises
.github/workflows         what GitHub runs, and when
```

## If something does not work

| You see                                         | Do this                                                          |
| ----------------------------------------------- | ---------------------------------------------------------------- |
| `Docker is either not running or misconfigured` | Start Docker Desktop and wait until it says it is running        |
| `Failed to connect to 127.0.0.1:5433`           | `npm run db`                                                     |
| `A compatible .NET SDK was not found`           | Install .NET 11. `global.json` decides which version is accepted |
| `Executable doesn't exist at ... chromium`      | `npx playwright install chromium`                                |
| Port 4200 or 5080 is already in use             | An old terminal is still running the shop. Close it              |

Next: [What QA is](01-what-qa-is.md)
