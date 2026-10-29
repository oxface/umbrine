# Repository engineering

`eng/` contains repository build, verification and maintenance scripts.

- `gloaming.json`, `prepare-gloaming.mjs`: version/manifest pin and SHA256 verification of the immutable Gloaming delivery retained in `vendor/gloaming/`. No source build or archive rewriting.
- `check-staged.mjs`: checks staged blobs and staged workspace dependencies in scratch storage without modifying the review snapshot.
- `generate-api.mjs`: frontend API types from native .NET OpenAPI; `--check` detects drift without writing.
- `test-integration.mjs`: isolated PostgreSQL test lifecycle and cleanup.
- Native automated eval/E2E lifecycle and profile-policy tests live in `tests/Umbrine.AppHostTests`; the JavaScript eval launcher and browser lifecycle script were removed.
- Browser journeys now live in `tests/e2e/` and run through Playwright Test; the superseded one-off `browser-smoke.js` was removed.
- `browser-review/`: E2E browser login, disposable business fixtures, environment/session checks and a Playwright CLI opener. Aspire owns lifecycle; requested local reviews use manual sign-in in a separate browser. See the [browser workflow](../docs/architecture/implementation/03-browser-review-workflow.md).

Local setup and CI use the same retained package archives and dependency locks. A sibling Gloaming checkout is not required.
See the [implementation guide](../docs/architecture/implementation/03-foundation-implementation.md) for commands.
