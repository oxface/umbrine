import './git-fixture.mjs';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { resolve } from 'node:path';
import test from 'node:test';
import { readChanges, selectChecks } from './selection.mjs';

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

void test('only verified release metadata trims frontend checks in fast CI', () => {
  const root = mkdtempSync(resolve(tmpdir(), 'umbrine-ci-version-'));
  const git = (...args) =>
    execFileSync('git', args, { cwd: root, encoding: 'utf8', stdio: 'pipe' }).trim();
  const versionProps = (version, assembly = '1.0.0.0') =>
    `<Project><PropertyGroup><Version>${version}</Version><AssemblyVersion>${assembly}</AssemblyVersion></PropertyGroup></Project>`;
  const manifest = (version) => JSON.stringify({ '.': version });
  const write = (paths) => {
    for (const [path, content] of Object.entries(paths))
      writeFileSync(resolve(root, path), content);
  };
  const commit = (message) => {
    git('add', '--all');
    git('commit', '-m', message);
    return git('rev-parse', 'HEAD');
  };
  const repository = {
    groups: [],
    projects: [{ name: 'help', path: 'apps/help', targets: { check: {}, build: {} } }],
  };
  const release = {
    'Version.props': versionProps('0.4.0'),
    '.release-please-manifest.json': manifest('0.4.0'),
    'CHANGELOG.md': '# 0.4.0\n',
  };

  try {
    git('init', '--initial-branch=main');
    git('config', 'user.name', 'CI fixture');
    git('config', 'user.email', 'ci@example.invalid');
    git('config', 'commit.gpgsign', 'false');
    write({
      'Version.props': versionProps('0.3.0'),
      '.release-please-manifest.json': manifest('0.3.0'),
      'CHANGELOG.md': '# 0.3.0\n',
    });
    const base = commit('Release base');
    const plan = (event, suite, comparison = {}) =>
      selectChecks(
        { ...readChanges(root, { base, event, ...comparison }), event, suite },
        repository,
      );

    write(release);
    const bump = commit('Version and changelog only');
    for (const [event, suite] of [
      ['pull_request', 'affected'],
      ['push', 'affected'],
      ['workflow_dispatch', 'ci'],
    ]) {
      const fast = plan(event, suite);
      assert.deepEqual(fast.webChecks, []);
      assert.equal(fast.backendSmoke, true);
      assert.equal(fast.releaseBuild, false);
      assert.match(fast.reasons.join('\n'), /release metadata only/i);
    }
    assert.deepEqual(plan('push', 'affected', { includeWorktree: true }).webChecks, []);
    for (const event of ['schedule', 'workflow_dispatch']) {
      const full = plan(event, 'full');
      assert.deepEqual(full.webChecks, ['help']);
      assert.equal(full.backend, true);
      assert.equal(full.releaseBuild, true);
    }
    assert.deepEqual(plan('push', 'affected', { base: 'missing' }).webChecks, ['help']);
    assert.deepEqual(plan('pull_request', 'affected', { paths: Object.keys(release) }).webChecks, [
      'help',
    ]);
    write({ 'Version.props': versionProps('0.4.0', '2.0.0.0') });
    git('add', 'Version.props');
    write({ 'Version.props': release['Version.props'] });
    assert.deepEqual(plan('push', 'affected', { includeWorktree: true }).webChecks, ['help']);
    git('restore', '--staged', 'Version.props');

    for (const [name, changes] of [
      ['assembly identity', { 'Version.props': versionProps('0.4.0', '2.0.0.0') }],
      ['version/manifest mismatch', { '.release-please-manifest.json': manifest('0.4.1') }],
      [
        'unrelated manifest entry',
        { '.release-please-manifest.json': '{".":"0.4.0","x":"1.0.0"}' },
      ],
      [
        'duplicate manifest entry',
        { '.release-please-manifest.json': '{".":"0.1.0",".":"0.4.0"}' },
      ],
      ['invalid manifest', { '.release-please-manifest.json': `\u00a0${manifest('0.4.0')}` }],
      ['mixed backend change', { 'application.cs': 'new code' }],
    ]) {
      write(changes);
      commit(name);
      assert.deepEqual(plan('push', 'affected').webChecks, ['help'], name);
      git('switch', '--detach', bump);
    }
    git('update-index', '--chmod=+x', 'Version.props');
    git('commit', '-m', 'Mode change');
    assert.deepEqual(plan('push', 'affected').webChecks, ['help']);
  } finally {
    rmSync(root, { recursive: true, force: true });
  }
});
