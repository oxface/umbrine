---
name: umbrine-browser
description: Verify Umbrine UI and business flows with Playwright using prepared disposable E2E accounts, or requested local review with manual sign-in.
---

# Umbrine browser verification

Use prepared **E2E** accounts by default. Read the [browser workflow](../../../docs/architecture/implementation/03-browser-review-workflow.md)
for setup, accounts and manual local sign-in. Use Aspire skills for AppHost lifecycle/monitoring
and the Playwright CLI skill for interactive browser commands.

## Choose the data boundary

- **Automated regression:** `pnpm test:e2e` owns an isolated E2E AppHost and deterministic
  inference. Select affected journeys with its documented environment options.
- **Interactive verification:** start the E2E AppHost and its finite `browser-review` resource,
  then use `pnpm browser:open`. Prepared owner, maintainer, reader and outsider sessions exercise
  real OIDC, CSRF, permissions, persistence and native workflow recovery with deterministic output.
- **Requested local review:** open a separate ephemeral `umbrine-local` Playwright session and
  expose its interactive dashboard. The user enters credentials into that same browser; resume
  after sign-in. Verify the account and intended organization before working on requested data.

Automated tests and fixture preparation only target E2E. Its environment marker must confirm
E2E and deterministic inference before any fixture writes. Local review has no stored-credential
bootstrap, automatic grants or fixtures. Keep local edits within the requested feature and use
normal application flows; broad resets and privilege changes need their own task scope.

## Prepare and inspect

Use the pinned npm CLI and exact AppHost. Inspect running resources before restarting; preserve
unrelated hosts and developer volumes. Wait for healthy portals and a fresh successful finite
`browser-review` run before opening E2E state. An acknowledged start is not completed preparation.
The opener checks the live environment and retained account before loading state.

Use separate named sessions for E2E actors and local review. Inspect mobile/desktop snapshots
and screenshots; save private evidence under ignored `.artifacts/`. Keep regression journeys for
meaningful behavior such as permission refusal, proposal recovery and unsent-input retention.
SQL can confirm bounded stored outcomes in a read-only transaction with a statement timeout;
exercise business writes through normal APIs/UI so authorization and audit are covered.

## Inference and completion

Deterministic E2E checks behavior, not model quality. When requested verification includes real
inference, use the local configured provider/allowance after manual sign-in, keep calls bounded
and report them. Use eval commands for model quality/judge comparisons.

E2E storage state is a credential: retain 0700 directories and 0600 files under ignored artifacts.
Local review uses in-memory browser state; credentials belong in the login form. Report the
profile, inference mode, exercised behavior and remaining limits. Close owned review browsers
and dashboard servers after use, and stop temporary E2E hosts unless retained for manual review.
Leave the user's local AppHost and unrelated projects running.
