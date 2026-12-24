# 8. CI/CD with GitHub Actions

Read alongside: `.github/workflows`

A test nobody runs protects nothing. CI runs them for every change, on a clean machine, without being asked.

## What happens to a pull request

```mermaid
flowchart LR
    push(["Push"]) --> lint["lint<br/>format, code rules, contract"]
    push --> unit["unit<br/>C# and Angular"]
    push --> integration["integration<br/>API and real PostgreSQL"]
    push --> image["image<br/>build the container"]
    image --> e2e["e2e<br/>test that container"]
    lint --> gate{"ci-gate"}
    unit --> gate
    integration --> gate
    e2e --> gate
    gate -- all passed --> merge["Merge allowed"]
    gate -- anything else --> blocked["Merge blocked"]
    class merge good
    class blocked bad

    classDef good fill:#dff3e4,stroke:#1d7a3e,color:#0b3018
    classDef bad fill:#fde2e0,stroke:#b3261e,color:#3b0906
```

The jobs run side by side, so the total time is that of the slowest path.

## Decisions worth copying

**Build once, test what you ship.** The `image` job builds a container with API and website. The `e2e` job tests
_that_ container, and the same one should go to staging and production. If you build again for production, you ship
something nobody tested.

**One required check.** Only `ci-gate` is marked as required in GitHub. It fails if any job failed, was cancelled
**or was skipped**. The last one matters: GitHub counts a skipped required check as passed, so a mistake in an `if:`
could turn your tests off without anyone noticing.

**The same commands as on your machine.** CI calls `npm run test:unit`, not a special script. "It fails only in CI"
becomes rare, and easier to reproduce.

**Evidence on failure.** Traces, screenshots and the API log are uploaded when E2E tests fail. A red cross without
evidence costs someone an afternoon.

**One retry, and it is visible.** Playwright retries once in CI and reports the test as _flaky_. Without a retry,
one hiccup blocks everybody. With three silent retries, real problems disappear. The nightly run uses no retries.

**Safe by default.**

- `permissions: contents: read`: a malicious package cannot push code with the workflow's token.
- Actions are pinned to a commit (`@3d3c42e...`), because a tag like `v7` can be moved to other code. Dependabot
  keeps them up to date.
- `npm ci` installs exactly what the lock file says. `npm install` may not.
- `timeout-minutes` on every job. The default is six hours.

## Set up GitHub once

In the repository: Settings → Rules → Rulesets → new branch ruleset for `main`:

1. Require a pull request before merging, with one approval.
2. Require status checks to pass: `ci-gate`.
3. Block force pushes.

Without this, everything above is only advice.

## After the merge: deploying

This repository has no server to deploy to, so your company's version of this part will differ. The order should not:

```mermaid
flowchart TD
    merge(["Merged"]) --> staging["Put the tested image<br/>on staging"]
    staging --> s1{{"Smoke tests on staging"}}
    s1 -- red --> stop["Stop.<br/>Customers saw nothing"]
    s1 -- green --> prod["Put the same image<br/>on production"]
    prod --> s2{{"Smoke tests on production"}}
    s2 -- red --> back["Put the previous<br/>image back"]
    s2 -- green --> done["Done. Keep watching"]
    class done good
    class stop,back bad

    classDef good fill:#dff3e4,stroke:#1d7a3e,color:#0b3018
    classDef bad fill:#fde2e0,stroke:#b3261e,color:#3b0906
```

As a workflow:

```yaml
jobs:
  deploy-staging:
    # put the tested image on staging
  smoke-staging:
    needs: deploy-staging
    uses: ./.github/workflows/smoke.yml
    with: { url: https://staging.example.com }
  deploy-production:
    needs: smoke-staging
    environment: production # GitHub can ask a person for approval here
  smoke-production:
    needs: deploy-production
    uses: ./.github/workflows/smoke.yml
    with: { url: https://www.example.com }
  roll-back:
    if: failure() && needs.smoke-production.result == 'failure'
    needs: smoke-production
    # put the previous image back
```

Two things to discuss with the developers before the first automatic deployment:

- **Database changes.** During a deployment the old and the new version run at the same time. Renaming a column
  breaks the old one. Add the new column first, use it, and remove the old one in a later release.
- **Rolling back.** Practise it on staging. A plan nobody has tried is a hope.

## Check your checks

A CI step can be green because everything is fine, or because it cannot fail. While building this repository we used
`dotnet package list --vulnerable` in the nightly run. It prints vulnerable packages and then **reports success**.
We found out by trying it. The replacement, `dotnet restore -warnaserror:NU1903,NU1904`, was tested with an old
package that has a known vulnerability before we trusted it.

Do that with every check you add: **break something on purpose and see it turn red.**

## How not to do it

| Bad habit                                   | What goes wrong                                      |
| ------------------------------------------- | ---------------------------------------------------- |
| `continue-on-error: true` to get rid of red | The test is off, and nobody remembers why            |
| "Just run it again" until it is green       | A real problem reaches production                    |
| Everything in one job                       | The first failure hides the others, and it is slow   |
| Tests run after the merge only              | `main` is broken for everyone                        |
| Passwords in the workflow file              | They stay in the history forever. Use GitHub secrets |

## Try it

Push this repository to your own GitHub account and open a pull request with bug 01 in it. Read the red run like a
developer would: how many clicks until you know what is wrong?

Next: [Flaky tests](09-flaky-tests.md)
