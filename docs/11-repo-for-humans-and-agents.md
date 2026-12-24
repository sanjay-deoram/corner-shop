# 11. A repository for humans and agents

People join, people leave, and more and more code is written with AI agents. All of them ask the same questions: What
is where? How do I run it? What are the rules here? How do I know I am done? A good repository answers them without
a meeting.

## What this one does

| File                                            | Answers                                                           |
| ----------------------------------------------- | ----------------------------------------------------------------- |
| `README.md`                                     | What is this and how do I start?                                  |
| `npm run help`                                  | Which commands are there? One list for C#, Angular and Playwright |
| `AGENTS.md`                                     | Rules and commands for AI agents. `CLAUDE.md` points to it        |
| `global.json`, `.nvmrc`                         | Which versions of .NET and Node?                                  |
| `Directory.Packages.props`, `package-lock.json` | Which package versions? Each in one place                         |
| `.editorconfig`, `.prettierrc`, ESLint          | What should code look like? Tools decide, not reviewers           |
| `Directory.Build.props`                         | Warnings are errors, everywhere                                   |
| `CODEOWNERS`, pull request template             | Who looks at it, and what do they need to know?                   |

## Principles

**Make rules executable.** "Please do not use fixed waits" in a document is forgotten in a month. A lint rule with a
clear message is not. Every rule a tool can check saves a discussion, and works for people and agents alike.

**One command per job.** `npm run test:unit` works on every machine and in CI. If someone needs three steps and a
password from a colleague, they will skip it.

**Error messages say what to do next.** Compare "values differ" with what our contract test prints: _"If the change is
intended, run `npm run contract:update` and commit the result."_

**Comments explain why.** The code already says what it does. Look at the comments in `CheckoutService.cs`: each one
stops a colleague from "simplifying" something important.

**Structure follows the product.** `Checkout`, `Catalog`, `Auth`, in the code and in the tests. You find the tests for
the checkout without searching.

## Working with AI agents

Agents write tests quickly, including useless ones. They tend to produce exactly what is in
`HowNotToTestPrices.cs`: tests that repeat the code and cannot fail. So:

- **Give them a way to check themselves**: fast tests, one lint command, a clear definition of done.
- **Write down what they cannot guess** in `AGENTS.md`, and keep it short. Long files are ignored, by people too.
- **Review the tests harder than the code.** Ask of every test: which bug would turn this red? Plant one and see. This
  is the skill that becomes _more_ valuable when code is cheap.
- **Never let the same session change the test to make it pass** without asking why it failed.

## How not to do it

- A README of twenty pages that was correct in 2023.
- A shared `utils` folder where nobody finds anything.
- Clever test base classes, four levels deep. A bit of repetition in tests is fine. A reader should understand a test
  without opening five files.
- Tests that need a person to prepare a database first.

Next: [At your company](12-at-your-company.md)
