# Repository engineering

`eng/` contains repository build, verification and maintenance scripts.

- `gloaming.json`, `prepare-gloaming.mjs`, `normalize-nuget.py`: temporary pinned-source NuGet distribution bridge, until Gloaming publishes immutable packages.
- `check-staged.mjs`: checks staged blobs and staged workspace dependencies in scratch storage without modifying the review snapshot.
- `generate-api.mjs`: frontend API types from native .NET OpenAPI; `--check` detects drift without writing.
- `test-integration.mjs`: isolated PostgreSQL test lifecycle and cleanup.
- `evals.mjs`: named offline/live/calibration profiles with exclusive ownership of the eval AppHost, native completion/exit inspection and cleanup. [Commands and budgets](../docs/architecture/03-inference-evals-implementation.md#evaluation-runners-and-commands) live in the inference guide.
- Browser journeys now live in `tests/e2e/` and run through Playwright Test; the superseded one-off `browser-smoke.js` was removed.

The bridge is still required for clean CI restores; it is not safe to remove merely because the first local setup completed. The verification scripts remain useful after immutable Gloaming packages replace that bridge.
See the [implementation guide](../docs/architecture/03-foundation-implementation.md) for commands.
