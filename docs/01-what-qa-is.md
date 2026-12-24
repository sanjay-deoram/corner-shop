# 1. What QA is

## The job in one sentence

You help the team **find out quickly whether a change is safe to give to customers**.

That is more than "finding bugs". A bug found by a customer costs a refund, a support call and some trust.
The same bug found two minutes after a developer typed it costs two minutes. Most of what you build is
about moving that moment earlier.

The later a bug is found, the more people it costs time:

```mermaid
flowchart LR
    idea["Before the code<br/><b>one question</b>"] --> typing["While coding<br/><b>two minutes</b>"]
    typing --> pr["In the pull request<br/><b>an hour</b>"]
    pr --> staging["Before the release<br/><b>a day,<br/>and a delay</b>"]
    staging --> live["At the customer<br/><b>refunds,<br/>support, trust</b>"]
    class idea,typing good
    class live bad

    classDef good fill:#dff3e4,stroke:#1d7a3e,color:#0b3018
    classDef bad fill:#fde2e0,stroke:#b3261e,color:#3b0906
```

You are not a gatekeeper who says yes or no at the end. If quality is one person's job, everyone else stops
doing it. Developers write tests too. You make that easy, you know where the risks are, and you notice
what nobody thought of.

## Words you will hear

| Word             | Meaning                                                                                           |
| ---------------- | ------------------------------------------------------------------------------------------------- |
| Unit test        | Checks one rule in memory. Milliseconds.                                                          |
| Integration test | Checks that parts work together, such as API and database.                                        |
| End-to-end (E2E) | Drives the whole system the way a customer does, in a real browser.                               |
| Smoke test       | A few quick checks after a deployment: is it up and wired together?                               |
| Regression test  | Any test you keep so that something that works today still works tomorrow.                        |
| Sanity check     | A quick manual look at the one thing that just changed.                                           |
| Exploratory test | A person investigating with a question in mind, without a script.                                 |
| Flaky test       | Passes and fails without any change in the code.                                                  |
| Test double      | A stand-in for something real. A _fake_ works in a simple way, a _mock_ checks how it was called. |
| Coverage         | Which lines ran during the tests. Not whether anything was checked.                               |
| CI/CD            | Building and testing every change automatically, then deploying it automatically.                 |

"Smoke" and "unit" are not opposites. One says **when and why** you run a test, the other says **how much
of the system** it includes. A regression suite contains unit, integration and E2E tests.

## Think in risks

You can never test everything. Three products with quantities 1 to 10, five coupon situations, three payment
results and four browsers already make 60,000 combinations. So you choose, and you choose by risk:

> risk = how bad it would be × how likely it is

For this shop:

| What could go wrong                      | How bad                    | How likely                              | So we                                                |
| ---------------------------------------- | -------------------------- | --------------------------------------- | ---------------------------------------------------- |
| Customer charged twice                   | Money and trust            | High: people double-click, Wi-Fi drops  | Test at three levels                                 |
| More items sold than we have             | Refunds, angry customers   | Only when busy, so nobody sees it early | Test with 20 simultaneous buyers and a real database |
| Someone reads another customer's order   | Data breach, legal trouble | One forgotten condition                 | Test every endpoint that takes an id                 |
| Wrong total                              | Money, every order         | Medium: many rules interact             | Many fast tests around the limits                    |
| Card on the product page is 2 pixels off | Nobody notices             | High                                    | No automated test                                    |

The last row matters as much as the others. Every test costs time to write, run and maintain. Deciding **not**
to test something, and being able to say why, is part of the job.

## Ask what happens when it goes wrong

New testers check that the feature works. Experienced ones spend most of their time on the other question.
For each step of a purchase, ask:

- What if it happens **twice**? (double-click, retry)
- What if it happens **at the same time** as something else? (two buyers, one item)
- What if it takes **forever**, or the answer never arrives? (payment provider down)
- What if the world **changed in between**? (price edited while the customer types the card number)
- What if the input is **empty, enormous, negative or strange**? (`%` in the search box)
- What if it is **someone else's**? (another customer's order id)
- What if it is **exactly** the limit? (a cart of $50.00)

Every one of these is a test in this repository. They work for any feature in any shop, so learn them by heart.

## Try it

Before you open the code, write down ten things that could go wrong in the checkout. Then read the test names
in `tests/Shop.IntegrationTests/Checkout`. Which did you miss? Which did you think of that we do not test?

Next: [Designing tests](02-designing-tests.md)
