import { hooksEnvironment } from '../git-fixture.mjs';
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { cpSync, mkdirSync, mkdtempSync, rmSync, symlinkSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const repository = fileURLToPath(new URL('../../../', import.meta.url));

void test('pre-push rejects an earlier invalid subject even when the latest commit is valid', (t) => {
  const scratch = mkdtempSync(join(tmpdir(), 'umbrine-commit-history-'));
  t.after(() => rmSync(scratch, { recursive: true, force: true }));
  const checkout = join(scratch, 'checkout');
  const remote = join(scratch, 'remote.git');
  const refs = 'refs/heads';
  // This test exercises its own installed pre-push hook, so it selects a fixture-owned hooks
  // directory instead of the disabled default. Lefthook refuses to install while a global
  // core.hooksPath exists, so global and system Git configuration are ignored entirely.
  const env = {
    ...process.env,
    ...hooksEnvironment(join(scratch, 'hooks')),
    GIT_CONFIG_GLOBAL: '/dev/null',
    GIT_CONFIG_NOSYSTEM: '1',
  };
  const git = (...args) =>
    execFileSync('git', ['-C', checkout, ...args], { encoding: 'utf8', stdio: 'pipe', env }).trim();

  mkdirSync(checkout);
  git('init', '-b', 'main');
  git('config', 'user.name', 'Umbrine test');
  git('config', 'user.email', 'git-test@example.test');
  git('config', 'commit.gpgSign', 'false');
  git('init', '--bare', '-b', 'main', remote);
  // Git clears command-scoped configuration for the receiving side of a local push; the bare
  // remote needs its own setting so developer-wide receive hooks cannot run there.
  git('--git-dir', remote, 'config', 'core.hooksPath', join(scratch, 'remote-hooks'));
  git('remote', 'add', 'origin', remote);
  git('commit', '--allow-empty', '-m', 'feat: create baseline');
  git('push', 'origin', 'main');
  git('remote', 'set-head', 'origin', 'main');

  for (const file of [
    'lefthook.yml',
    'commitlint.config.mjs',
    'eng/repository/hooks/pre-push/commit-history.mjs',
  ]) {
    const destination = join(checkout, file);
    mkdirSync(dirname(destination), { recursive: true });
    cpSync(join(repository, file), destination);
  }
  symlinkSync(join(repository, 'node_modules'), join(checkout, 'node_modules'), 'junction');
  execFileSync('pnpm', ['exec', 'lefthook', 'install', 'pre-push'], { cwd: checkout, env });

  git('switch', '-c', 'topic');
  git('commit', '--allow-empty', '-m', 'feat: implement workflow');
  git('switch', '-c', 'broken-review', 'main');
  git('merge', '--no-ff', 'topic', '-m', 'merge: integrate workflows');
  const invalid = git('rev-parse', 'HEAD');
  git('commit', '--allow-empty', '-m', 'chore: update review branch');
  const push = (destination) =>
    spawnSync('git', ['push', 'origin', `HEAD:${refs}/${destination}`], {
      cwd: checkout,
      encoding: 'utf8',
      env,
    });
  const checkRejected = (destination) => {
    const result = push(destination);
    assert.equal(result.status, 1, result.stdout + result.stderr);
    assert.match(result.stdout + result.stderr, /type-enum/);
  };

  checkRejected('new-review');
  git('push', '--no-verify', 'origin', `${invalid}:${refs}/published-review`);
  checkRejected('published-review');

  git('symbolic-ref', '--delete', 'refs/remotes/origin/HEAD');
  checkRejected('no-default');

  git('switch', 'main');
  git('commit', '--allow-empty', '-m', 'chore: integrate workflows');
  const valid = push('validated-review');
  assert.equal(valid.status, 0, valid.stdout + valid.stderr);
});
