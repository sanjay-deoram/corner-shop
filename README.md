# Corner Shop: learn QA on a real shop

A small online shop, built to teach quality assurance the way it is done in production. The shop is deliberately small,
but the parts that usually go wrong are real: prices, coupons, stock, payments, logins.

**New here? Start with [lesson 0](docs/00-setup.md), then follow [the QA playbook](docs/QA-PLAYBOOK.md) from top to bottom.**

Built with Angular 22, .NET 11, xUnit v4, Playwright, PostgreSQL and GitHub Actions.

## Quick start

You need .NET 11, Node 26 and Docker.

```bash
npm ci
npx playwright install chromium
npm run help      # all commands
npm run db        # PostgreSQL
npm run dev:api   # second terminal
npm run dev:web   # third terminal, then open http://localhost:4200
```

## Lessons

| #   | Lesson                                                                      | You learn to                                           |
| --- | --------------------------------------------------------------------------- | ------------------------------------------------------ |
| 0   | [Setup and tour](docs/00-setup.md)                                          | Run everything once                                    |
| 1   | [What QA is](docs/01-what-qa-is.md)                                         | Think in risks                                         |
| 2   | [Designing tests](docs/02-designing-tests.md)                               | Choose which tests to write                            |
| 3   | [Unit tests](docs/03-unit-tests.md)                                         | Test rules, and recognise tests that prove nothing     |
| 4   | [Integration tests](docs/04-integration-tests.md)                           | Catch overselling, double payments and data leaks      |
| 5   | [Angular tests](docs/05-angular-tests.md)                                   | Test pages the way customers see them                  |
| 6   | [Playwright](docs/06-playwright.md)                                         | Test whole journeys without flaky tests                |
| 7   | [Suites and strategy](docs/07-suites-and-strategy.md)                       | Decide what runs where and when: smoke, regression     |
| 8   | [CI/CD](docs/08-ci-cd.md)                                                   | Build a pipeline that people trust                     |
| 9   | [Flaky tests](docs/09-flaky-tests.md)                                       | Find causes instead of adding waits                    |
| 10  | [Bugs](docs/10-bugs.md)                                                     | Report, hunt and prevent them                          |
| 11  | [A repository for humans and agents](docs/11-repo-for-humans-and-agents.md) | Make the right way the easy way                        |
| 12  | [At your company](docs/12-at-your-company.md)                               | Introduce all this in an existing product              |
| 13  | [Day to day](docs/13-day-to-day.md)                                         | Handle new features, new bugs, fixes and old bug lists |
|     | **[The QA playbook](docs/QA-PLAYBOOK.md)**                                  | **Everything, in order, with checklists**              |

Then practise: [12 planted bugs and four writing exercises](exercises/README.md).

## Never do this

`tests/Shop.AntiPatterns` and `tests/e2e/anti-patterns` contain bad tests on purpose. They are green, and they stay green
when the shop is broken. CI does not run them.

## Using it for real

Payments are simulated, and demo data is created at startup. In the `Production` environment, the API refuses to start with
either the simulated payment provider or insecure cookies. Known gaps are listed in part 3 of the playbook.
