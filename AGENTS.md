# Instructions for AI agents

A small shop used to teach QA. The tests are the product: treat them with more care than the shop itself.

## Commands

Run `npm run help` for the full list. Everything runs from the repository root.

| Task                              | Command                                                                                   |
| --------------------------------- | ----------------------------------------------------------------------------------------- |
| Fast check while working          | `npm run test:unit`, `npm run test:web`                                                   |
| API and database (needs Docker)   | `npm run test:integration`                                                                |
| Browser (needs `npm run db`)      | `npm run test:e2e`                                                                        |
| Formatting, lint, generated types | `npm run lint`, `npm run contract:check`                                                  |
| After an intended API change      | `npm run contract:update`, commit both files                                              |
| After changing an entity          | `dotnet ef migrations add <Name> --project src/api/Shop.Api --output-dir Data/Migrations` |

## Where things go

- Business rules: `src/api/Shop.Domain`. No database, HTTP or framework packages there.
- Prices are only calculated in `PriceCalculator`. The website never calculates or sends prices, except the total the
  customer saw.
- A new test goes to the lowest level that can catch the bug: see `docs/07-suites-and-strategy.md`.

## Rules for tests

- Each test creates its own products and customers. Never rely on demo data, other tests or test order.
- Expected values are written out, never calculated with the code's own formula.
- No fixed waits, no `DateTime.Now`, no conditions in tests, no `test.skip`.
- Find elements by role or label. CSS selectors are not allowed in specs.
- A bug fix starts with a test that fails because of the bug. Show that it failed.
- Never weaken or delete a test to get a green run. If a test is wrong, explain why.
- Smoke tests are read-only and assume nothing about the data. They run in production.

## Rules for docs

- Diagrams are Mermaid blocks inside the Markdown, never images. Draw one only when something moves or branches.
- Numbers, test names and commands in the lessons are real. If you change them in the code, change them there too.

## Do not touch

- `tests/Shop.AntiPatterns` and `tests/e2e/anti-patterns` are bad on purpose. Do not fix them or copy from them.
- `src/web/src/app/api/schema.d.ts`, `contracts/openapi.json` and `Data/Migrations` are generated.
- `exercises/bugs/*.patch` must keep applying. If you change a line that a patch touches, update the patch.
- `SignInPage` has no component tests, and no test covers the cookie flags, a missing product at checkout, or a search
  text above the API's limit. All four are exercises.

## Done means

`npm run lint`, `dotnet format Shop.slnx --verify-no-changes` and every suite your change affects pass. If you touched code
near a planted bug, `npm run bug verify <number>` passes too.
