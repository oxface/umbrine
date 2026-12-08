// Tests that create, mutate or query Git repositories import this module first.
// Git hooks export GIT_DIR, GIT_INDEX_FILE and related variables. Commands that inherit them
// target the repository being committed instead of their working directory, so a fixture's
// init, config, commit, reset or push would rewrite the developer's repository. Fixtures set
// their commit identity explicitly, so the global and system configuration stay available.
import { mkdtempSync, rmSync } from 'node:fs';
import { join } from 'node:path';
import { tmpdir } from 'node:os';

for (const name of Object.keys(process.env)) {
  if (name.startsWith('GIT_')) delete process.env[name];
}

// Developer-wide hooks and templates must not run in fixture repositories: `--no-verify`
// still runs post-index-change, prepare-commit-msg, post-commit and reference-transaction.
// Command-scoped configuration overrides global, system and fixture-local settings. The hooks
// path is never created, inside a fresh private directory so no other process can supply it.
const owner = mkdtempSync(join(tmpdir(), 'umbrine-git-fixture-'));
process.on('exit', () => rmSync(owner, { recursive: true, force: true }));
Object.assign(process.env, hooksEnvironment(join(owner, 'no-hooks')));

/**
 * Environment for a fixture whose test exercises its own installed hooks.
 * @param {string} hooks Fixture-owned hooks directory.
 */
export function hooksEnvironment(hooks) {
  return {
    GIT_CONFIG_COUNT: '2',
    GIT_CONFIG_KEY_0: 'core.hooksPath',
    GIT_CONFIG_VALUE_0: hooks,
    GIT_CONFIG_KEY_1: 'init.templateDir',
    GIT_CONFIG_VALUE_1: '',
  };
}
