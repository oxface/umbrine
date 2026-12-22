import '../git-fixture.mjs';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { copyFileSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, resolve } from 'node:path';
import test from 'node:test';
import {
  prepare,
  publish,
  refreshLocks,
  restore,
  trackedLocks,
  validateCandidate,
} from './nuget-lockfiles.mjs';
import {
  centralVersions,
  parseLock,
  verifyCentralPins,
  verifyRequests,
} from './nuget-lock-policy.mjs';

const repositoryRoot = resolve(import.meta.dirname, '../../..');
const head = 'a'.repeat(40);
const baseSha = 'd'.repeat(40);
const mergeBase = 'e'.repeat(40);
const path = 'src/Library/packages.lock.json';
const updatedPath = 'src/Direct/packages.lock.json';
const hash = (seed) => `${seed.repeat(86)}==`;
// The Dependabot bump moves the fixture package; its dependency moves with it.
const fixtureLock = ({ fixture = '1.0.1', dependency = '2.0.0', unrelated = {} } = {}) =>
  JSON.stringify(
    {
      version: 2,
      dependencies: {
        'net10.0': {
          'Umbrine.LockFixture': {
            type: 'Direct',
            requested: `[${fixture}, ${fixture}]`,
            resolved: fixture,
            contentHash: hash(fixture === '1.0.0' ? 'A' : 'B'),
            dependencies: { 'Umbrine.LockDependency': dependency },
          },
          'Umbrine.LockDependency': {
            type: 'Transitive',
            resolved: dependency,
            contentHash: hash(dependency === '1.0.0' ? 'C' : 'D'),
          },
          'Unrelated.Root': {
            type: 'Direct',
            requested: '[5.0.0, 5.0.0]',
            resolved: '5.0.0',
            contentHash: hash('I'),
            dependencies: { 'Unrelated.Package': '3.0.0' },
          },
          'umbrine.library': {
            type: 'Project',
            dependencies: {
              'Umbrine.LockFixture': `[${fixture}, ${fixture}]`,
              'Unrelated.Root': '[5.0.0, 5.0.0]',
            },
          },
          'Unrelated.Package': {
            type: 'Transitive',
            resolved: '3.0.0',
            contentHash: hash('E'),
            ...unrelated,
          },
        },
      },
    },
    null,
    2,
  );
const previousLock = fixtureLock({ fixture: '1.0.0', dependency: '1.0.0' });
const content = fixtureLock();
const props = (version) =>
  `<Project><PropertyGroup><ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally></PropertyGroup><ItemGroup><PackageVersion Include="Umbrine.LockFixture" Version="[${version}]" /><PackageVersion Include="Unrelated.Root" Version="[5.0.0]" /></ItemGroup></Project>`;
const candidate = (lock = content) => ({ version: 1, head, files: [{ path, content: lock }] });
const options = () => ({
  repository: 'owner/repo',
  number: 1,
  head,
  allowedPaths: [path],
  trustedLocks: [previousLock],
});
const pull = () => ({
  state: 'open',
  user: { login: 'dependabot[bot]' },
  head: { sha: head, ref: 'dependabot/nuget/servicing', repo: { full_name: 'owner/repo' } },
  base: { sha: baseSha, ref: 'main', repo: { full_name: 'owner/repo' } },
});
const file = (text) => ({
  type: 'file',
  encoding: 'base64',
  content: Buffer.from(text).toString('base64'),
});

function server(overrides = {}) {
  const calls = [];
  let reads = 0;
  const files = {
    [`Directory.Packages.props?ref=${mergeBase}`]:
      overrides.baseProps ?? props(overrides.baseVersion ?? '1.0.0'),
    [`Directory.Packages.props?ref=${head}`]: overrides.headProps ?? props('1.0.1'),
    [`${path}?ref=${head}`]: previousLock,
    ...overrides.files,
  };
  const api = async (route, body, method) => {
    calls.push({ route, body, method });
    if (route === '/pulls/1') return overrides.pull?.(++reads) ?? pull();
    if (route === `/compare/${baseSha}...${head}`) return { merge_base_commit: { sha: mergeBase } };
    if (route.startsWith('/contents/') && Object.hasOwn(files, route.slice(10)))
      return file(files[route.slice(10)]);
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

const writes = (calls) =>
  calls.filter(
    ({ route, method }) =>
      route === '/git/trees' ||
      route === '/git/commits' ||
      method === 'PATCH' ||
      route.endsWith('/dispatches'),
  );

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
  assert.deepEqual(calls.at(-1).body, { ref: 'dependabot/nuget/servicing' });
});

void test('malformed, unrelated, duplicate and stale artifacts never reach the GitHub API', async () => {
  const entry = (change) => {
    const lock = JSON.parse(content);
    Object.assign(lock.dependencies['net10.0']['Unrelated.Package'], change);
    return JSON.stringify(lock, null, 2);
  };
  const renamed = JSON.parse(content);
  renamed.dependencies['net10.0']['../Unrelated'] =
    renamed.dependencies['net10.0']['Unrelated.Package'];
  for (const value of [
    { ...candidate(), head: 'c'.repeat(40) },
    { ...candidate(), version: 2 },
    { ...candidate(), files: [{ path: '.github/workflows/ci.yml', content }] },
    { ...candidate(), files: [{ path: '../src/Library/packages.lock.json', content }] },
    { ...candidate(), files: [{ path, content: '{}' }] },
    { ...candidate(), files: [{ path, content: '{' }] },
    { ...candidate(), files: [candidate().files[0], candidate().files[0]] },
    candidate(JSON.stringify(renamed, null, 2)),
    candidate(entry({ resolved: '3.0.0;evil' })),
    candidate(entry({ contentHash: 'not-a-sha512' })),
    candidate(entry({ type: 'Package' })),
    candidate(entry({ type: ['Transitive'] })),
    candidate(entry({ dependencies: { 'Other.Package': '9.0.0', 'other.package': '1.0.0' } })),
    candidate(entry({ source: 'https://attacker.example/feed' })),
    candidate(entry({ dependencies: { 'Other.Package': 'latest' } })),
    candidate(JSON.stringify({ ...JSON.parse(content), extra: true }, null, 2)),
    // NuGet consumers may read duplicate keys differently from JSON.parse.
    candidate(JSON.stringify(JSON.parse(content))),
    candidate(content.replace('"version": 2,', '"version": 2,\n  "version": 2,')),
  ]) {
    const { api, calls } = server();
    await assert.rejects(publish(value, { ...options(), api }));
    assert.equal(calls.length, 0);
  }
  assert.throws(() => validateCandidate(candidate(), head, []));
});

void test('lock changes outside the repaired dependency change never reach the branch', async () => {
  const tampered = (change) => {
    const lock = JSON.parse(content);
    change(lock.dependencies['net10.0']);
    return JSON.stringify(lock, null, 2);
  };
  const unexplained = /not explained by central version changes: .*unrelated\.package/;
  for (const [lock, reason, overrides] of [
    [fixtureLock({ unrelated: { resolved: '2.9.0', contentHash: hash('F') } }), unexplained],
    [fixtureLock({ unrelated: { contentHash: hash('F') } }), /conflicting content hashes/],
    [
      fixtureLock({ dependency: '1.0.0' }).replace(hash('C'), hash('F')),
      /LockDependency 1\.0\.0 has conflicting content hashes/,
    ],
    [
      tampered((graph) => {
        Object.assign(graph['Umbrine.LockFixture'], {
          requested: '[1.0.2, 1.0.2]',
          resolved: '1.0.2',
        });
      }),
      /LockFixture requests a version other than its central version/,
    ],
    [
      tampered((graph) => {
        graph['Injected.Package'] = {
          type: 'Transitive',
          resolved: '1.0.0',
          contentHash: hash('G'),
        };
      }),
      /not explained by central version changes: .*injected\.package/,
    ],
    [
      content,
      /not explained by central version changes: .*umbrine\.lockfixture/,
      { baseVersion: '1.0.1' },
    ],
    // A dependency edge claimed for the bumped package cannot lower an existing package.
    [
      tampered((graph) => {
        graph['Umbrine.LockFixture'].dependencies['Unrelated.Package'] = '2.9.0';
        Object.assign(graph['Unrelated.Package'], { resolved: '2.9.0', contentHash: hash('F') });
      }),
      /downgrades .*unrelated\.package 3\.0\.0 to 2\.9\.0/,
    ],
    // A package version already recorded by a trusted lock keeps its recorded dependencies.
    [
      tampered((graph) => {
        graph['Umbrine.LockDependency'].dependencies = { 'Unrelated.Package': '3.1.0' };
        Object.assign(graph['Unrelated.Package'], { resolved: '3.1.0', contentHash: hash('F') });
      }),
      /changes the dependencies of a recorded version: .*umbrine\.lockdependency 2\.0\.0/,
      { trustedLocks: [previousLock, fixtureLock()] },
    ],
    [
      tampered((graph) => {
        delete graph['Umbrine.LockFixture'].dependencies;
        delete graph['Umbrine.LockDependency'];
      }),
      /changes the dependencies of a recorded version: .*umbrine\.lockfixture 1\.0\.1/,
      { trustedLocks: [previousLock, fixtureLock()] },
    ],
    [
      tampered((graph) => {
        graph['Umbrine.LockFixture'].dependencies = { 'umbrine.lockdependency': '2.0.0' };
      }),
      /changes the dependencies of a recorded version: .*umbrine\.lockfixture 1\.0\.1/,
      { trustedLocks: [previousLock, fixtureLock()] },
    ],
    // Dependabot's own update of another lock records the bumped version, even when the
    // artifact leaves that lock out.
    [
      tampered((graph) => {
        graph['Umbrine.LockFixture'].dependencies['Unrelated.Package'] = '3.1.0';
        Object.assign(graph['Unrelated.Package'], { resolved: '3.1.0', contentHash: hash('F') });
      }),
      /changes the dependencies of a recorded version: .*umbrine\.lockfixture 1\.0\.1/,
      {
        allowedPaths: [path, updatedPath],
        files: { [`${updatedPath}?ref=${head}`]: fixtureLock() },
      },
    ],
    // Removal is judged by the previous graph, not by edges the candidate claims.
    [
      tampered((graph) => {
        graph['Umbrine.LockFixture'].dependencies['Unrelated.Package'] = '3.0.0';
        delete graph['Unrelated.Package'];
      }),
      /not explained by central version changes: .*unrelated\.package/,
    ],
    // NuGet resolves the lowest requested version; no request names these later versions.
    [
      tampered((graph) => {
        Object.assign(graph['Umbrine.LockDependency'], {
          resolved: '2.0.1',
          contentHash: hash('F'),
        });
      }),
      /lockdependency resolves 2\.0\.1, which no resolved package requests/,
    ],
    // A package cannot justify its own higher version, alone or together with another one.
    [
      tampered((graph) => {
        Object.assign(graph['Umbrine.LockDependency'], {
          resolved: '9.9.0',
          contentHash: hash('F'),
          dependencies: { 'Umbrine.LockDependency': '9.9.0' },
        });
      }),
      /lockdependency resolves 9\.9\.0, which no resolved package requests/,
    ],
    [
      tampered((graph) => {
        Object.assign(graph['Umbrine.LockDependency'], {
          resolved: '9.9.0',
          contentHash: hash('F'),
          dependencies: { 'Injected.Package': '9.0.0' },
        });
        graph['Injected.Package'] = {
          type: 'Transitive',
          resolved: '9.0.0',
          contentHash: hash('G'),
          dependencies: { 'Umbrine.LockDependency': '9.9.0' },
        };
      }),
      /lockdependency resolves 9\.9\.0, which no resolved package requests/,
    ],
    [
      tampered((graph) => {
        delete graph['Umbrine.LockDependency'];
      }),
      /umbrine\.lockfixture requests umbrine\.lockdependency, which has no entry/,
    ],
    [
      tampered((graph) => {
        graph['Umbrine.LockFixture'].dependencies['Unrelated.Package'] = '[3.0.0, 3.1.0)';
        graph['Umbrine.LockDependency'].dependencies = { 'Unrelated.Package': '3.1.0' };
        Object.assign(graph['Unrelated.Package'], { resolved: '3.1.0', contentHash: hash('F') });
      }),
      /unrelated\.package resolves 3\.1\.0 outside a requested range/,
    ],
    // Text that NuGet reads the same way still never changes without an explanation.
    [
      tampered((graph) => {
        graph['unrelated.package'] = graph['Unrelated.Package'];
        delete graph['Unrelated.Package'];
      }),
      /not explained by central version changes: .*unrelated\.package/,
    ],
    [content.replace('"version": 2,', '"version": 1,'), /changes its lock version/],
    // Projects change only their requests for packages whose central version changed.
    [
      tampered((graph) => {
        const { dependencies } = graph['umbrine.library'];
        dependencies['umbrine.lockfixture'] = dependencies['Umbrine.LockFixture'];
        delete dependencies['Umbrine.LockFixture'];
      }),
      /not explained by central version changes: .*umbrine\.library/,
    ],
    [
      tampered((graph) => {
        delete graph['umbrine.library'].dependencies['Unrelated.Root'];
      }),
      /not explained by central version changes: .*umbrine\.library/,
    ],
    // Without a central version, no project request can justify the version of a package.
    [
      tampered((graph) => {
        graph['umbrine.library'].dependencies['Unrelated.Package'] = '3.1.0';
        Object.assign(graph['Unrelated.Package'], { resolved: '3.1.0', contentHash: hash('F') });
      }),
      /not explained by central version changes: .*umbrine\.library/,
      {
        baseProps: props('1.0.0').replace(
          '</ItemGroup>',
          '<PackageVersion Include="Unrelated.Package" Version="3.0.0" /></ItemGroup>',
        ),
      },
    ],
    // NuGet resolves the lowest version an open central range allows, never a later one.
    [
      tampered((graph) => {
        Object.assign(graph['Umbrine.LockFixture'], { requested: '[1.0.1, )', resolved: '1.0.5' });
      }),
      /LockFixture resolves 1\.0\.5 instead of its central version/,
      {
        baseProps: props('1.0.0').replace('[1.0.0]', '1.0.0'),
        headProps: props('1.0.1').replace('[1.0.1]', '1.0.1'),
      },
    ],
  ]) {
    const { api, calls } = server(overrides);
    const allowedPaths = overrides?.allowedPaths ?? options().allowedPaths;
    const trustedLocks = overrides?.trustedLocks ?? options().trustedLocks;
    await assert.rejects(
      publish(candidate(lock), { ...options(), allowedPaths, trustedLocks, api }),
      reason,
    );
    assert.deepEqual(writes(calls), []);
  }
});

void test('dependencies the bumped package version declares may add and raise packages', async () => {
  const lock = JSON.parse(content);
  const graph = lock.dependencies['net10.0'];
  Object.assign(graph['Umbrine.LockFixture'].dependencies, {
    'New.Dependency': '1.0.0',
    'Unrelated.Package': '3.1.0',
  });
  graph['New.Dependency'] = { type: 'Transitive', resolved: '1.0.0', contentHash: hash('H') };
  Object.assign(graph['Unrelated.Package'], { resolved: '3.1.0', contentHash: hash('F') });
  const raised = JSON.stringify(lock, null, 2);

  const { api, calls } = server();
  assert.deepEqual(await publish(candidate(raised), { ...options(), api }), { published: true });
  assert.deepEqual(calls.find(({ route }) => route === '/git/trees').body.tree, [
    { path, content: raised, mode: '100644', type: 'blob' },
  ]);
});

void test('every tracked lock passes the strict schema and resolves its central and requested versions', () => {
  const central = centralVersions(
    readFileSync(resolve(repositoryRoot, 'Directory.Packages.props'), 'utf8'),
  );
  const failures = [];
  for (const lockPath of trackedLocks(repositoryRoot)) {
    try {
      const lock = parseLock(readFileSync(resolve(repositoryRoot, lockPath), 'utf8'));
      verifyCentralPins(lock, central);
      verifyRequests(lock);
    } catch (error) {
      failures.push(`${lockPath}: ${error.message}`);
    }
  }
  assert.deepEqual(failures, []);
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
