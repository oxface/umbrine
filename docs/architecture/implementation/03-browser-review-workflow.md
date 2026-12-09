# Browser verification and local review

Prepared disposable E2E accounts are the default for agent browser
verification. Local review is requested separately: the founder signs in directly in the shared
browser. The [browser skill](../../../.agents/skills/umbrine-browser/SKILL.md) owns agent operating
instructions; this guide owns setup and implementation details.

## Environments

| Mode | Data and accounts | Inference | Lifecycle |
| --- | --- | --- | --- |
| Automated regression | Disposable E2E database/realm; individual journeys create their own data | Deterministic transport; real allowance | `pnpm test:e2e`; native Aspire test hosting owns cleanup |
| Interactive E2E | Same E2E topology with prepared review accounts and sample workspace | Deterministic | Manually started E2E AppHost; retained until explicitly stopped |
| Requested local review | Existing local data; founder enters credentials in the review browser | Configured OpenAI/Foundry provider and allowance | Normal local AppHost; no login/bootstrap resource |

All three use real browser sign-in, application cookies, CSRF, authorization, module persistence
and business operations. E2E's deterministic client replaces inference transport while retaining
actual allowance enforcement, the native MAF graph, checkpointing and human proposal adoption. It does not assess model
quality. Use the [eval profiles](03-inference-evals-implementation.md#evaluation-runners-and-commands)
for bounded live generation and judge checks. Local inference remains subject to the actual
installation/organization allowance; browser preparation itself makes no provider calls.
The [workforce portal](../../operator/03-first-administration-slice.md) can fund disposable
organizations through its real staff boundary. Automated Hiring journeys do this explicitly;
interactive review requires a staff grant before generation.

## Interactive E2E

From the repository root, with the normal pnpm/npm/.NET dependencies and Chromium installed:

```bash
pnpm browser:e2e:start
pnpm browser:open --portal hiring
pnpm browser:open --as reader --portal personnel --mobile
```

The start command selects the E2E AppHost and enables its finite `browser-review` resource.
Wait for that resource to finish with exit code zero before opening a session. Its native
endpoint references supply dynamically allocated origins in both manual and native-hosted runs.
An already running E2E host without automatic seeding can use `pnpm browser:e2e:seed` instead.

| Account | Workspace access |
| --- | --- |
| `review-owner` | Organization founder/technical administrator, grant authority and all current business permissions |
| `review-maintainer` | Active member with the Review maintainers business role; no implicit technical/grant administration |
| `review-reader` | Active member with current view permissions; business writes refused |
| `review-outsider` | Umbrine account with no workspace membership; organization access refused |

The E2E realm import owns these disposable identities and their public test-only password.
They are not added to the local realm. Fixture preparation signs them in normally, creates a
`Browser review workspace`, accepts actual organization invitations, assigns business roles and
creates recorded/draft people plus published/draft criteria through CSRF-protected HTTP APIs.
One recorded person has an account link and responsible People Partner; one criterion has two
published revisions. It never writes account or permission tables directly. Rerunning fills missing named fixtures
without deleting or rewriting existing records; stopping this nonpersistent host discards its data.

Prepared state and `ready.json` live under `.artifacts/browser-review/e2e/`. Each actor has a
separate session. Automated domain journeys can set `UMBRINE_REVIEW_FIXTURE_PORTAL` to a customer
portal (`organization`, `personnel`, `hiring` or `growth`). This keeps real Keycloak authentication,
returns to the chosen BFF's `/api/session` endpoint and seeds all customer APIs through that BFF,
without loading unrelated portal UIs. `ready.json` records this mode. Interactive setup defaults
to the full portal sign-in contract, which the common browser-review journey also verifies.
The opener prints its named Playwright CLI session, for example:

```bash
pnpm exec playwright cli -s=umbrine-e2e-owner snapshot
pnpm exec playwright cli -s=umbrine-e2e-owner resize 390 844
pnpm exec playwright cli -s=umbrine-e2e-owner screenshot --filename=.artifacts/browser-review/e2e/mobile.png
pnpm exec playwright cli -s=umbrine-e2e-owner close
pnpm browser:e2e:stop
```

Journeys that mutate the prepared workspace pass a unique `UMBRINE_REVIEW_ORGANIZATION_NAME`
to `eng/browser-review/setup.mjs` for each invocation. This isolates business state when the same
journey is repeated in one disposable AppHost. Interactive preparation defaults to the reusable
`Browser review workspace`; the override never resets or deletes an existing workspace.

`browser:open` opens E2E only and defaults to the owner and Organization portal. `--as`, `--portal`, `--mobile`
and `--headed` select the actor, portal and browser presentation. Retained E2E sessions expire
when the disposable stack is replaced; restart `browser-review` to prepare fresh state.

The opener uses the pinned Playwright Chromium download. Run `pnpm test:certs` to trust the
ASP.NET Core development certificate before opening a portal. On a constrained
machine, running local Umbrine, another project, manual E2E and native-hosted E2E simultaneously
can exhaust pnpm's runtime thread capacity (`Os code 11`). Run manual E2E and the complete
regression suite sequentially when the machine is constrained: close the owned reviewer browser and
stop its disposable E2E host before starting the suite. Preserve the local host and unrelated
projects.

When a shared machine approaches its per-user task limit, run the isolated test host with
`DOTNET_PROCESSOR_COUNT=2 pnpm test:e2e` (plus the usual journey selector). Keep heavy builds,
formatting and other hosted suites sequential. Keycloak native-thread creation failures and
Kestrel thread-pool warnings are infrastructure symptoms; inspect them before treating a login
timeout as a product regression. Preserve unrelated running projects.

## Requested local review

Start the normal local AppHost with `pnpm dev` and discover its actual public portal URL through
Aspire. When the founder requests a review of their existing data, open a separate, ephemeral
Playwright CLI browser without importing E2E storage state:

```bash
pnpm exec playwright cli -s=umbrine-local open https://localhost:17446 --browser=chromium --config=eng/browser-review/playwright.config.json
pnpm exec playwright cli show --port 0
```

The second command serves Playwright’s interactive dashboard on an allocated loopback port.
Open its reported URL in a browser that supports interactive control, select the tab under `umbrine-local` and enable
**interactive mode** in its toolbar. The founder controls that browser to enter credentials.
Continue automation in the named
session after sign-in, verifying `/api/session` and the intended organization. Merely signing in
through another browser tab does not authenticate the Playwright session.

Local credentials are entered directly in the login form. There are no browser-review secret
parameters, automatic local login, local fixtures or account/permission provisioning. Keep this
session in memory for the requested review, then close `umbrine-local` and the owned dashboard.
The application remains running. Screenshots and notes belong under ignored `.artifacts/`.

The local AppHost owns only the actual developer application/infrastructure. The disposable E2E
AppHost owns its prepared-account resource and realm fixtures. Real local inference still uses
the existing Foundry parameters and organization allowance; manual browser sign-in adds no
inference configuration or model calls.

## Isolation, privacy and database inspection

Development-only `/api/development/browser-environment` reports the AppHost profile and
inference selection without credentials or database contents. It is excluded from OpenAPI and
not mapped outside Development or without an explicit profile. Setup/opening checks each portal.
The automated Playwright global setup requires `e2e` plus deterministic inference before any
journey, protecting against accidentally directing regression fixtures at local data. This
marker is an operational configuration check, not an authentication mechanism.

Login state files are credentials: directories use 0700, files 0600 and the whole artifact tree
is ignored. Screenshots, notes and transcripts remain private artifacts. The E2E opener checks
the saved user ID against a live `/api/session` before loading the state into Playwright.
Automated verification writes credentials to a private temporary directory owned by the test
project. Native reports are retained separately under `.artifacts/test-runs/<run-id>/browser/`.

For stored-outcome inspection, use pgAdmin or resolve the exact local Postgres resource through
Aspire. Read bounded relevant rows inside `BEGIN READ ONLY`, with a statement timeout, and end
the transaction. Keep connection credentials within the client/container; never print complete
Aspire environment snapshots. Use normal application flows for business changes so permissions,
validation, concurrency and audit remain exercised. Database reads do not establish UI correctness.

## Readiness after identity or orchestration changes

Fresh E2E success does not prove that an existing local identity volume has adopted a new realm
or client configuration. Before declaring local sign-in ready, use Aspire to confirm health,
then check discovery for the required realms and the actual public portal's `/auth/login`
response. It must redirect to the intended provider/realm rather than return 500. This check
needs no account credentials or customer-data writes. Full local sign-in still follows the
manual-credential boundary above.

Native identity health checks require both current realm discovery endpoints. The local model
regression verifies the import bind mount independently of the persisted data volume, and CI
checks each import filename against its declared realm. Existing Keycloak realms are skipped
on import: changing their clients/callbacks requires an explicit configuration update, not an
assumption that restarting has overwritten them. Do not reset local volumes to make a readiness
check pass.
