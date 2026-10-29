# Repository engineering

`eng/` contains repository build, verification and maintenance scripts.

- `gloaming.json`, `prepare-gloaming.mjs`, `normalize-nuget.py`: temporary pinned-source NuGet distribution bridge, until Gloaming publishes immutable packages.
- `check-staged.mjs`: checks staged blobs and staged workspace dependencies in scratch storage without modifying the review snapshot.
- `generate-api.mjs`: frontend API types from native .NET OpenAPI; `--check` detects drift without writing.
- `test-integration.mjs`: isolated PostgreSQL test lifecycle and cleanup.
- Native automated eval/E2E lifecycle and profile-policy tests live in `tests/Umbrine.AppHostTests`; the JavaScript eval launcher and browser lifecycle script were removed.
- Browser journeys now live in `tests/e2e/` and run through Playwright Test; the superseded one-off `browser-smoke.js` was removed.

The bridge is still required for clean CI restores; it is not safe to remove merely because the first local setup completed. The verification scripts remain useful after immutable Gloaming packages replace that bridge.
See the [implementation guide](../docs/architecture/03-foundation-implementation.md) for commands.
