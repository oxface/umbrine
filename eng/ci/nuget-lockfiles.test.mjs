import './git-fixture.mjs';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { copyFileSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, resolve } from 'node:path';
import test from 'node:test';
import { prepare, publish, refreshLocks, restore, validateCandidate } from '../nuget-lockfiles.mjs';

const repositoryRoot = resolve(import.meta.dirname, '../..');
const head = 'a'.repeat(40);
const path = 'src/Library/packages.lock.json';
const content = JSON.stringify({ version: 2, dependencies: { 'net10.0': {} } });
const candidate = () => ({ version: 1, head, files: [{ path, content }] });
const options = () => ({ repository: 'owner/repo', number: 1, head, allowedPaths: [path] });
const pull = () => ({
  state: 'open',
  user: { login: 'dependabot[bot]' },
  head: { sha: head, ref: 'dependabot/nuget/servicing', repo: { full_name: 'owner/repo' } },
  base: { ref: 'main', repo: { full_name: 'owner/repo' } },
});

function server(overrides = {}) {
  const calls = [];
  let reads = 0;
  const api = async (route, body, method) => {
    calls.push({ route, body, method });
    if (route === '/pulls/1') return overrides.pull?.(++reads) ?? pull();
    if (route === `/git/commits/${head}`) return { tree: { sha: 'old-tree' } };
    if (route.startsWith('/git/commits/') && !body)
      return overrides.commit ?? { tree: { sha: 'old-tree' } };
    if (route === '/git/trees') return { sha: overrides.tree ?? 'new-tree' };
    if (route === '/git/commits') return { sha: 'b'.repeat(40) };
    if (route.includes('/git/refs/')) {
      if (overrides.race) throw new Error('Update is not a fast-forward');
      return {};
    }
    if (route.endsWith('/dispatches')) {
      if (overrides.dispatchFailure) throw new Error('Dispatch unavailable');
      return undefined;
    }
    throw new Error(`Unexpected API request: ${route}`);
  };
  return { calls, api };
}

void test('repair writes only validated locks, fast-forwards the bot branch and starts automatic CI', async () => {
  const { api, calls } = server();
  assert.deepEqual(await publish(candidate(), { ...options(), api }), { published: true });
  assert.deepEqual(calls.find(({ route }) => route === '/git/trees').body.tree, [
    { path, content, mode: '100644', type: 'blob' },
  ]);
  assert.deepEqual(calls.find(({ route }) => route === '/git/commits').body.parents, [head]);
  assert.deepEqual(calls.find(({ method }) => method === 'PATCH').body, {
    sha: 'b'.repeat(40),
    force: false,
  });
  assert.deepEqual(calls.at(-1).body, {
    ref: 'dependabot/nuget/servicing',
    inputs: { e2e_suite: 'ci' },
  });
});

void test('malformed, unrelated, duplicate and stale artifacts never reach the GitHub API', async () => {
  for (const value of [
    { ...candidate(), head: 'c'.repeat(40) },
    { ...candidate(), version: 2 },
    { ...candidate(), files: [{ path: '.github/workflows/ci.yml', content }] },
    { ...candidate(), files: [{ path: '../src/Library/packages.lock.json', content }] },
    { ...candidate(), files: [{ path, content: '{}' }] },
    { ...candidate(), files: [{ path, content: '{' }] },
    { ...candidate(), files: [candidate().files[0], candidate().files[0]] },
  ]) {
    const { api, calls } = server();
    await assert.rejects(publish(value, { ...options(), api }));
    assert.equal(calls.length, 0);
  }
  assert.throws(() => validateCandidate(candidate(), head, []));
});

void test('forks, other authors, non-NuGet branches and non-main bases are refused before writes', async () => {
  for (const mutate of [
    (pr) => {
      pr.head.repo.full_name = 'attacker/repo';
    },
    (pr) => {
      pr.user.login = 'someone';
    },
    (pr) => {
      pr.head.ref = 'main';
    },
    (pr) => {
      pr.head.ref = 'dependabot/nuget/../../main';
    },
    (pr) => {
      pr.base.ref = 'topic';
    },
  ]) {
    const { api, calls } = server({
      pull: () => {
        const pr = pull();
        mutate(pr);
        return pr;
      },
    });
    await assert.rejects(publish(candidate(), { ...options(), api }));
    assert.equal(calls.length, 1);
  }
});

void test('closed, advanced and concurrently updated PRs retain their existing branch', async () => {
  for (const overrides of [
    { pull: () => ({ ...pull(), state: 'closed' }) },
    {
      pull: () => {
        const pr = pull();
        pr.head.sha = 'c'.repeat(40);
        return pr;
      },
      commit: { tree: { sha: 'old-tree' }, parents: [] },
    },
    {
      pull: (read) => {
        const pr = pull();
        if (read > 1) pr.head.sha = 'c'.repeat(40);
        return pr;
      },
    },
    {
      pull: (read) => {
        const pr = pull();
        if (read > 1) pr.head.ref = 'dependabot/nuget/renamed';
        return pr;
      },
    },
  ]) {
    const { api, calls } = server(overrides);
    assert((await publish(candidate(), { ...options(), api })).skipped);
    assert(!calls.some(({ method }) => method === 'PATCH'));
    assert(!calls.some(({ route }) => route.endsWith('/dispatches')));
  }
  const { api, calls } = server({ race: true });
  await assert.rejects(publish(candidate(), { ...options(), api }), /fast-forward/);
  assert(!calls.some(({ route }) => route.endsWith('/dispatches')));
});

void test('draft conversion stops lock repair before updating the branch or dispatching CI', async () => {
  for (const draftRead of [1, 2]) {
    const { api, calls } = server({ pull: (read) => ({ ...pull(), draft: read === draftRead }) });
    assert.deepEqual(await publish(candidate(), { ...options(), api }), {
      skipped: 'PR is a draft',
    });
    assert(!calls.some(({ method }) => method === 'PATCH'));
    assert(!calls.some(({ route }) => route.endsWith('/dispatches')));
  }
});

void test('retrying a failed dispatch reuses the exact existing repair without another commit', async () => {
  const failed = server({ dispatchFailure: true });
  await assert.rejects(publish(candidate(), { ...options(), api: failed.api }), /Dispatch/);
  const retried = server({
    pull: () => {
      const pr = pull();
      pr.head.sha = 'b'.repeat(40);
      return pr;
    },
    commit: {
      parents: [{ sha: head }],
      tree: { sha: 'new-tree' },
      message: 'chore(deps): refresh solution NuGet locks',
    },
  });
  assert((await publish(candidate(), { ...options(), api: retried.api })).published);
  assert(!retried.calls.some(({ route, body }) => route === '/git/commits' && body));
  assert(!retried.calls.some(({ method }) => method === 'PATCH'));
  assert(retried.calls.at(-1).route.endsWith('/dispatches'));
});

void test('already matching locks produce no publication or CI loop', async () => {
  const empty = server();
  assert((await publish({ ...candidate(), files: [] }, { ...options(), api: empty.api })).skipped);
  assert.equal(empty.calls.length, 0);
  const unchanged = server({ tree: 'old-tree' });
  assert((await publish(candidate(), { ...options(), api: unchanged.api })).skipped);
  assert(!unchanged.calls.some(({ method }) => method === 'PATCH'));
});

void test(
  'native CPM ProjectReference lock drift is repaired solution-wide without touching the index',
  { timeout: 120_000 },
  () => {
    const root = mkdtempSync(resolve(tmpdir(), 'umbrine-nuget-locks-'));
    const write = (path, bytes) => {
      mkdirSync(dirname(resolve(root, path)), { recursive: true });
      writeFileSync(resolve(root, path), bytes);
    };
    const run = (command, args, cwd = root) =>
      execFileSync(command, args, {
        cwd,
        encoding: 'utf8',
        stdio: ['ignore', 'pipe', 'pipe'],
        env: {
          ...process.env,
          GIT_AUTHOR_NAME: 'Lock fixture',
          GIT_AUTHOR_EMAIL: 'locks@example.invalid',
          GIT_COMMITTER_NAME: 'Lock fixture',
          GIT_COMMITTER_EMAIL: 'locks@example.invalid',
        },
      });
    try {
      mkdirSync(resolve(root, 'feed'));
      copyFileSync(resolve(repositoryRoot, 'global.json'), resolve(root, 'global.json'));
      write(
        'NuGet.Config',
        `<configuration><packageSources><clear/><add key="fixture" value="${root}/feed"/></packageSources></configuration>`,
      );
      write(
        'Package/Fixture.csproj',
        '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><PackageId>Umbrine.LockFixture</PackageId></PropertyGroup></Project>',
      );
      for (const version of ['1.0.0', '1.0.1'])
        run('dotnet', [
          'pack',
          'Package/Fixture.csproj',
          '-o',
          'feed',
          `-p:PackageVersion=${version}`,
          '-m:1',
        ]);
      const central = (version) =>
        `<Project><PropertyGroup><ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally><FixtureVersion>[${version}]</FixtureVersion></PropertyGroup><ItemGroup><PackageVersion Include="Umbrine.LockFixture" Version="$(FixtureVersion)"/></ItemGroup></Project>`;
      write('Directory.Packages.props', central('1.0.0'));
      write(
        'Directory.Build.props',
        `<Project><PropertyGroup><TargetFramework>net10.0</TargetFramework><RestorePackagesWithLockFile>true</RestorePackagesWithLockFile><RestorePackagesPath>${root}/packages</RestorePackagesPath></PropertyGroup></Project>`,
      );
      write(
        'src/Library/Library.csproj',
        '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Umbrine.LockFixture"/></ItemGroup></Project>',
      );
      write(
        'tests/Consumer/Consumer.csproj',
        '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><ProjectReference Include="../../src/Library/Library.csproj"/></ItemGroup></Project>',
      );
      write(
        'Umbrine.slnx',
        '<Solution><Project Path="src/Library/Library.csproj"/><Project Path="tests/Consumer/Consumer.csproj"/></Solution>',
      );
      write('.gitignore', '**/obj/\n**/bin/\npackages/\nfeed/\n');
      restore(root);
      run('git', ['init', '--initial-branch=main']);
      run('git', ['add', '.']);
      run('git', ['commit', '-m', 'fixture baseline']);
      write('Directory.Packages.props', central('1.0.1'));
      run('dotnet', ['restore', 'src/Library/Library.csproj', '--force-evaluate']);
      const tracked = ['src/Library/packages.lock.json', 'tests/Consumer/packages.lock.json'];
      run('git', ['add', 'Directory.Packages.props', tracked[0]]);
      run('git', ['commit', '-m', 'partial dependency update']);
      const partialHead = run('git', ['rev-parse', 'HEAD']).trim();
      assert.throws(
        () => restore(root),
        (error) => /NU1004/.test(error.stdout.toString()),
      );
      const index = run('git', ['diff', '--cached', '--binary']);
      const result = prepare(root, partialHead);
      assert(result.files.some(({ path }) => path === tracked[1]));
      for (const file of result.files)
        assert.equal(
          JSON.parse(file.content).dependencies['net10.0']['Umbrine.LockFixture'].resolved,
          '1.0.1',
        );
      assert.equal(run('git', ['diff', '--cached', '--binary']), index);
      restore(root);
      write('Reviewed.md', 'reviewed snapshot\n');
      run('git', ['add', 'Reviewed.md']);
      write('Reviewed.md', 'unreviewed follow-up\n');
      const reviewedIndex = run('git', ['diff', '--cached', '--binary']);
      refreshLocks(root);
      const first = tracked.map((path) => readFileSync(resolve(root, path), 'utf8'));
      refreshLocks(root);
      assert.equal(run('git', ['diff', '--cached', '--binary']), reviewedIndex);
      assert.equal(readFileSync(resolve(root, 'Reviewed.md'), 'utf8'), 'unreviewed follow-up\n');
      assert.deepEqual(
        tracked.map((path) => readFileSync(resolve(root, path), 'utf8')),
        first,
      );
      run('git', ['add', ...tracked]);
      run('git', ['commit', '-m', 'complete dependency update']);
      assert.deepEqual(prepare(root, run('git', ['rev-parse', 'HEAD']).trim()).files, []);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  },
);
