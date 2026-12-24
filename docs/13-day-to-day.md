# 13. Day to day: features, bugs and fixes

The other lessons explain the tools. This one explains your week: what you do when a feature arrives, when a bug
arrives, and when a developer says "it is fixed, can you test it?"

| What happens         | What you do                                                     | What it leaves behind            |
| -------------------- | --------------------------------------------------------------- | -------------------------------- |
| A feature is planned | Ask questions, agree on a test list                             | Clear rules, before any code     |
| A feature is built   | Review its tests, add what is missing, explore it by hand       | Tests in the same pull request   |
| A bug is reported    | Reproduce it, make it small, report it, judge how bad it is     | A report, and a test that fails  |
| A fix is ready       | See the test fail without the fix and pass with it, look around | A regression test                |
| A quiet afternoon    | Go through old bugs and group them by cause                     | Tests where it keeps going wrong |

## A new feature

```mermaid
flowchart LR
    ask["<b>Before</b><br/>questions,<br/>test list"] --> build["<b>During</b><br/>code and tests<br/>together"]
    build --> review["<b>Pull request</b><br/>review the tests,<br/>CI green"]
    review --> explore["<b>Staging</b><br/>try to<br/>break it"]
    explore --> live["<b>Live</b><br/>smoke tests,<br/>then watch"]
    explore -- found something --> build
```

1. **Before the code.** Ask the seven questions from [lesson 1](01-what-qa-is.md) and agree on a test list with the
   developer: what is tested, and at which level. Twenty minutes here saves days later.
2. **During.** The developer writes the unit and integration tests, in the same pull request as the feature. "Tests come
   in the next sprint" means there will be no tests.
3. **In the pull request.** You review the tests. Ask of each one: which bug would turn this red? Add an E2E test only if
   customers can now do something new that costs money when it breaks.
4. **Before the release.** Explore it by hand for 30 to 45 minutes. You are not repeating the test list. You are looking
   for what nobody put on it.
5. **After the release.** Smoke tests, then watch errors and orders for a while.

If you only hear about a feature when it is finished, that is the first thing to change.

## A new bug

From the report to the day it can never come back unnoticed:

```mermaid
flowchart TD
    report(["Bug reported"]) --> hurt{{"Losing money or<br/>data right now?"}}
    hurt -- yes --> back["Roll back first"]
    back --> repro
    hurt -- no --> repro["Reproduce it, make it small"]
    repro --> test["Write a test that is red"]
    test --> fix["Fix the bug,<br/>the test turns green"]
    fix --> relatives{{"Same mistake<br/>somewhere else?"}}
    relatives -- yes --> test
    relatives -- no --> hand["Repeat the steps by hand"]
    hand --> merge["Merge and close"]
    merge --> forever["The test runs on<br/>every pull request"]
    class test bad
    class fix,forever good

    classDef good fill:#dff3e4,stroke:#1d7a3e,color:#0b3018
    classDef bad fill:#fde2e0,stroke:#b3261e,color:#3b0906
```

1. **Are customers losing money or data right now?** Roll back first. Investigate afterwards.
2. **Reproduce it**, and remove steps until nothing can be removed. [Lesson 10](10-bugs.md) shows how, and what a good
   report looks like.
3. **Find the layer.** Is the API's answer wrong, or does the page explain a correct answer badly? This decides where the
   test goes.
4. **Write a test that fails because of the bug.** You or the developer, whoever is closer to it.

## A fix is ready to test

People use two words here, and they are different jobs:

- **Retesting**: is _this_ bug gone?
- **Regression testing**: does everything _else_ still work?

CI does nearly all of the second. You concentrate on the first:

1. The regression test is in the same pull request as the fix. If it is missing, the pull request is not finished.
2. **See it fail without the fix.** Put the old code back, run the test, and read the message. A test you have never seen
   red may be checking nothing.
3. Repeat the steps from the report by hand, on staging. Then try the cases next to them.
4. **Look for relatives.** The same mistake is often made in more than one place.
5. Merge when CI is green, and close the bug. From now on the test runs on every pull request. That is all a regression
   suite is.

## One bug, from report to regression test

This one is real. We found it in this shop while writing this lesson, after 349 green tests and 18 browser tests.

**The report**

> **A shared link says we do not sell mugs, but we do**
>
> 1. Open `/?q=mug&page=9` while there is only one page of results. Old bookmarks and shared links look like this.
>
> **Expected**: the shop says that this page does not exist, and helps me back. The shop does sell a mug.
> **Actual**: `1 products`, followed by `Nothing matches "mug". Try a shorter word.`
>
> **Impact**: the customer leaves. Low severity: there is a way around it, and it is rare.

**Which layer?** The API answers `{"items": [], "page": 9, "totalItems": 1}`. That is correct: there is one product, and it
is not on page 9. The page shows a correct answer in a wrong way, because it treated "this page is empty" as "nothing was
found".

**Which level?** It is tempting to write a browser test, because we found it in a browser. But it is about what one page
shows for one answer. That is an Angular test, and it takes milliseconds:

```ts
it('leads back to the first page when the page in the address no longer exists', async () => {
  const { user, http } = await renderPage(CatalogPage, { q: 'mug', page: '9' });
  await TestBed.inject(Router).navigateByUrl('/?q=mug&page=9');
  http.expectOne(isProductRequest).flush({ items: [], page: 9, pageSize: 12, totalItems: 16 });

  await user.click(await screen.findByRole('link', { name: 'Go to the first page' }));

  await vi.waitFor(() => expect(TestBed.inject(Router).url).toBe('/?q=mug'));
```

**Relatives.** Two more turned up within minutes of looking:

- A shop without any products also said `Nothing matches ""`, although nobody had searched.
- `/?page=99999` is more than the API accepts. The customer saw "We could not load the products", with a "Try again" button
  that could never work.

Each got its own test. All three were red before the fix and green after it.

**See it yourself**

```bash
git checkout 3cdddb7~1 -- src/web/src/app/catalog/catalog-page.ts   # the old page, with today's tests
npm run test:web                                                    # three red tests
git checkout HEAD -- src/web/src/app/catalog/catalog-page.ts        # the fixed page again
```

The whole change is [commit 3cdddb7](https://github.com/sanjay-deoram/corner-shop/commit/3cdddb7).

**How could this get through?** We had a test for an empty search result, and it was a good one. Nobody had asked what
else can make a page empty. That question is now part of how we look at every list.

## Does every bug get a test?

By default, yes. The exceptions are small, and you should be able to name them:

| Situation                                      | Test?                                                        |
| ---------------------------------------------- | ------------------------------------------------------------ |
| Money, data, security, or customers cannot buy | Always. Often at two levels                                  |
| A rule or a page behaves wrongly               | Yes, at the lowest level that shows it                       |
| A tool could forbid it everywhere              | A lint rule or a type is better than a test                  |
| A typo, or two pixels                          | No                                                           |
| The feature disappears next month              | No                                                           |
| "We cannot reproduce it"                       | Not yet. Add logging, so that the next report tells you more |

## Old bugs

At a company with few tests, the bug list is the best source you have. It shows what **really** breaks there. But do not
turn every old bug into a browser test. You would get a slow suite that guards yesterday's problems.

Take the last 20 to 30 bugs, and fill in one line for each:

| Bug                             | What did it cost? | Cause                | Lowest level that catches it | Test exists? |
| ------------------------------- | ----------------- | -------------------- | ---------------------------- | ------------ |
| Shipping charged at exactly $50 | Money             | Limit                | Unit                         | No           |
| More sold than we had           | Refunds           | Two at the same time | Integration                  | No           |
| Shared link says "no mugs"      | A lost sale       | Unclear empty state  | Angular                      | Yes          |
| Nothing can be clicked          | All sales         | Layout               | E2E                          | No           |

Then:

1. **Group by cause, not by page.** Five bugs with coupons mean that the price rules need proper unit tests, not five
   separate patches.
2. **Sort by cost.** Start with what was expensive and can happen again. Skip what cannot come back.
3. **Test the rule, not only the one case.** For the $50 bug that means 49.99, 50.00 and 50.01.
4. **Prove it.** The bug is already fixed, so the new test is green at once, and that says nothing. Undo the fix on your
   own machine, see the test turn red, and put the fix back.

Of the 12 bugs in our bug hunt, 6 are caught by integration tests, 3 by unit tests, 2 by Angular tests and 1 by a browser
test. We chose those bugs ourselves, so your numbers will be different. But if nearly all of yours seem to need a browser
test, look again at the level.

## Who does what?

| Developer                                       | You                                                                   |
| ----------------------------------------------- | --------------------------------------------------------------------- |
| Writes unit, Angular and most integration tests | Decide with them what is worth testing, and where                     |
| Writes the regression test with the fix         | Check that it can fail, and look for relatives                        |
| Keeps CI green for their own change             | Keep the suite fast, trusted and easy to use                          |
|                                                 | Write the E2E and smoke tests, explore by hand, and watch the pattern |

Teams divide this differently, and that is fine. What does not work is developers writing the code and you writing _all_ the
tests, a week later.

## How not to do it

| Bad habit                                               | What goes wrong                                              |
| ------------------------------------------------------- | ------------------------------------------------------------ |
| One E2E test for every bug                              | An hour of tests after a year, and half of them flaky        |
| "I clicked it, it works", and the bug is closed         | It comes back in three months, and nobody notices            |
| Writing the test after the fix, and never seeing it red | It may be checking nothing                                   |
| Fixing three other things in the same pull request      | Nobody can see what fixed the bug, or undo only that         |
| Testing only the exact steps from the report            | The relatives reach the customers                            |
| Naming a test after a ticket: `Bug_4711`                | Nobody knows what is broken when it fails. Describe the rule |

## Try it

1. There is one more relative of the bug above, and it is still in the shop. What else in the address goes to the API, and
   has a limit? Write the report, the failing test and the fix.
2. The report above shows a second, tiny mistake that has nothing to do with paging. Would you put it in the same pull
   request? Would you write a test for it?
3. Take the last 20 bugs of your own company, and fill in the table. Discuss it with a developer.

The answers to 1 and 2 are in [exercises/answers.md](../exercises/answers.md).

Now put it all together: [the QA playbook](QA-PLAYBOOK.md)
