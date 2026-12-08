import './git-fixture.mjs';
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import {
  chmodSync,
  existsSync,
  mkdirSync,
  mkdtempSync,
  readFileSync,
  rmSync,
  writeFileSync,
} from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';

// Every test file that creates, mutates or queries a Git repository, including this one,
// imports ./git-fixture.mjs first.
const fixtureTests = [
  'build/version.test.mjs',
  'ci/comparison.test.mjs',
  'ci/selection.test.mjs',
  'ci/verify.test.mjs',
  'hooks/check-staged.test.mjs',
  'hooks/commit-history.test.mjs',
  'nuget-locks/nuget-lockfiles.test.mjs',
];

void test('Git fixture tests leave the repository that runs a hook untouched', () => {
  const sentinel = mkdtempSync(join(tmpdir(), 'umbrine-hook-sentinel-'));
  try {
    // Developer-wide hooks and templates must not run in fixture repositories either.
    const fired = join(sentinel, 'hook-fired');
    const config = join(sentinel, 'xdg');
    const template = join(sentinel, 'template');
    for (const hooks of [join(sentinel, 'global-hooks'), join(template, 'hooks')]) {
      mkdirSync(hooks, { recursive: true });
      for (const name of [
        'pre-commit',
        'prepare-commit-msg',
        'commit-msg',
        'post-commit',
        'post-index-change',
        'post-checkout',
        'post-merge',
        'pre-push',
        'reference-transaction',
      ]) {
        writeFileSync(join(hooks, name), `#!/bin/sh\necho "$0" >> '${fired}'\n`);
        chmodSync(join(hooks, name), 0o755);
      }
    }
    mkdirSync(join(config, 'git'), { recursive: true });
    writeFileSync(
      join(config, 'git/config'),
      `[core]\n\thooksPath = ${join(sentinel, 'global-hooks')}\n[init]\n\ttemplateDir = ${template}\n`,
    );

    const git = (...args) =>
      execFileSync('git', ['-C', sentinel, ...args], { encoding: 'utf8', stdio: 'pipe' }).trim();
    git('init', '--quiet', '--initial-branch=main');
    git(
      '-c',
      'user.name=Owner',
      '-c',
      'user.email=owner@example.test',
      '-c',
      'commit.gpgSign=false',
      'commit',
      '--quiet',
      '--allow-empty',
      '-m',
      'sentinel',
    );
    const sentinelConfig = readFileSync(join(sentinel, '.git/config'), 'utf8');
    const head = git('rev-parse', 'HEAD');

    // A pre-commit hook runs with these variables pointing at the committing repository.
    const run = spawnSync(
      process.execPath,
      [
        '--test',
        '--test-isolation=none',
        // The native graph test reads the Nx project graph and creates no repository.
        '--test-skip-pattern=native .NET graph',
        ...fixtureTests,
      ],
      {
        cwd: import.meta.dirname,
        encoding: 'utf8',
        env: {
          // A nested test runner that inherits the parent's context reports nothing.
          ...Object.fromEntries(
            Object.entries(process.env).filter(([name]) => name !== 'NODE_TEST_CONTEXT'),
          ),
          GIT_DIR: join(sentinel, '.git'),
          GIT_INDEX_FILE: join(sentinel, '.git/index'),
          XDG_CONFIG_HOME: config,
        },
      },
    );

    assert.equal(run.status, 0, run.stdout + run.stderr);
    assert.match(run.stdout, /^ℹ pass [1-9]/m);
    assert.match(run.stdout, /^ℹ fail 0$/m);
    assert.equal(readFileSync(join(sentinel, '.git/config'), 'utf8'), sentinelConfig);
    assert.equal(git('rev-parse', 'HEAD'), head);
    assert.equal(existsSync(fired) ? readFileSync(fired, 'utf8') : '', '');
  } finally {
    rmSync(sentinel, { recursive: true, force: true });
  }
});
