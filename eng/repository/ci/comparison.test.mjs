import '../git-fixture.mjs';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { resolve } from 'node:path';
import test from 'node:test';
import { readChanges } from './selection.mjs';

void test('push comparison includes changes from failed or cancelled intervening pushes', () => {
  const root = mkdtempSync(resolve(tmpdir(), 'umbrine-ci-history-'));
  const git = (args, input) =>
    execFileSync('git', args, {
      cwd: root,
      input,
      encoding: 'utf8',
      stdio: ['pipe', 'pipe', 'pipe'],
      env: {
        ...process.env,
        GIT_AUTHOR_NAME: 'CI fixture',
        GIT_AUTHOR_EMAIL: 'ci@example.invalid',
        GIT_COMMITTER_NAME: 'CI fixture',
        GIT_COMMITTER_EMAIL: 'ci@example.invalid',
      },
    }).trim();
  try {
    git(['init', '--bare', '--initial-branch=main']);
    const empty = git(['mktree'], '');
    const green = git(['commit-tree', empty, '-m', 'Last successful CI']);
    const backend = git(['hash-object', '-w', '--stdin'], 'backend change');
    const backendTree = git(['mktree'], `100644 blob ${backend}\tbackend.cs\n`);
    const interrupted = git(['commit-tree', backendTree, '-p', green, '-m', 'Interrupted push']);
    const docs = git(['hash-object', '-w', '--stdin'], 'documentation change');
    const headTree = git(
      ['mktree'],
      `100644 blob ${backend}\tbackend.cs\n100644 blob ${docs}\tREADME.md\n`,
    );
    const head = git(['commit-tree', headTree, '-p', interrupted, '-m', 'Following push']);
    git(['update-ref', 'refs/heads/main', head]);
    const result = readChanges(root, { base: green, event: 'push' });
    assert.equal(result.base, green);
    assert.equal(result.fallback, undefined);
    assert.deepEqual(new Set(result.paths), new Set(['backend.cs', 'README.md']));
    assert.deepEqual(readChanges(root, { base: interrupted, event: 'push' }).paths, ['README.md']);

    const unrelated = git(['commit-tree', empty, '-m', 'Unrelated history']);
    for (const base of ['', 'missing', '0'.repeat(40), head, unrelated]) {
      const invalid = readChanges(root, { base, event: 'push' });
      assert.equal(invalid.base, null);
      assert.match(invalid.fallback, /full coverage/);
    }
  } finally {
    rmSync(root, { recursive: true, force: true });
  }
});
