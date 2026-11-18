import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { resolve } from 'node:path';
import test from 'node:test';
import { capabilities, readRepository, selectChecks } from './selection.mjs';

const root = resolve(import.meta.dirname, '../..');
const repository = readRepository(root);
const select = (paths, options = {}) => selectChecks({ paths, ...options }, repository);

void test('native .NET graph preserves references, SDK inputs, serial builds and real test execution', () => {
  const { nodes, dependencies } = repository.graph;
  assert(
    dependencies['Umbrine.Growth'].some(({ target }) => target === 'Umbrine.Personnel.Contracts'),
  );
  for (const node of Object.values(nodes)) {
    if (!node.data.metadata?.technologies?.includes('dotnet')) continue;
    for (const [name, target] of Object.entries(node.data.targets)) {
      if (name.startsWith('compile') || name === 'test' || name === 'restore') {
        assert.equal(target.cache, false, `${node.name}:${name}`);
        assert.equal(target.parallelism, false, `${node.name}:${name}`);
      }
      if (name.startsWith('compile')) {
        assert.match(target.options.command, /-m:1/);
        assert(target.inputs.includes('{workspaceRoot}/Directory.Build.props'));
      }
    }
  }
  assert(nodes['Umbrine.AppHostTests'].data.targets.test);
  assert.equal(nodes['@umbrine/help'].data.targets.build.executor, 'nx:run-script');
});

void test('one uncached serial batch target delegates to the native Aspire runner', () => {
  const { targets } = repository.graph.nodes['browser-journeys'].data;
  assert.deepEqual(Object.keys(targets), ['batch']);
  const target = targets.batch;
  assert.equal(target.cache, false);
  assert.equal(target.parallelism, false);
  assert.equal(target.options.command, 'pnpm test:e2e --configuration Release --no-build');
  assert(target.dependsOn.some(({ projects }) => projects.includes('Umbrine.AppHostTests')));
  const dependencies = repository.graph.dependencies['browser-journeys'].map(
    ({ target }) => target,
  );
  assert(dependencies.includes('Umbrine.AppHostTests'));
  for (const project of repository.projects) assert(dependencies.includes(project.name));
});

void test('runtime provider, contract and migration changes retain every browser journey', () => {
  for (const path of [
    'src/Modules/Personnel/Umbrine.Personnel/People.Candidates.cs',
    'src/Modules/Personnel/Umbrine.Personnel.Contracts/PersonnelDirectoryContracts.cs',
    'src/Modules/Personnel/Umbrine.Personnel/Persistence/Migrations/new.cs',
  ]) {
    const plan = select([path]);
    assert.equal(plan.backend, true);
    assert.deepEqual(
      plan.testFiles,
      Object.keys(repository.journeys)
        .sort()
        .map((file) => `tests/e2e/${file}`),
    );
  }
});

void test('batch count changes sharding without changing coverage and rejects invalid counts', () => {
  const paths = ['src/Umbrine.Server/Program.cs'];
  const before = select(paths);
  for (const batches of [1, 4, 16]) {
    const plan = select(paths, { batches });
    assert.deepEqual(plan.testFiles, before.testFiles);
    assert.equal(plan.matrix.include.length, batches);
    assert.deepEqual(
      plan.matrix.include.map(({ shard }) => shard),
      Array.from({ length: batches }, (_, index) => `${index + 1}/${batches}`),
    );
  }
  assert.deepEqual(select(['README.md'], { batches: 4 }).matrix.include, []);
  for (const batches of [0, 17, 1.5, NaN])
    assert.throws(() => select(paths, { batches }), /Browser batches/);
});

void test('evaluation presets retain agent selection and explicit provider-call budgets', () => {
  const targets = repository.graph.nodes.repository.data.targets;
  const smoke = targets['evals-smoke'].configurations['candidate-briefs'].args;
  assert(smoke.includes('Evaluation__Agent=hiring-candidate-brief'));
  assert(smoke.includes('Evaluation__MaxCalls=2'));
  const regression = targets['evals-regression'].configurations['opening-types'].args;
  assert(regression.includes('Evaluation__MaxCalls=153'));
  for (const name of ['evals-offline', 'evals-smoke', 'evals-regression', 'evals-calibrate']) {
    assert.equal(targets[name].cache, false);
    assert.equal(targets[name].parallelism, false);
  }
});

void test('unowned nested browser files fail inventory validation', () => {
  const directory = mkdtempSync(resolve(tmpdir(), 'umbrine-ci-inventory-'));
  try {
    mkdirSync(resolve(directory, 'eng/ci'), { recursive: true });
    mkdirSync(resolve(directory, 'tests/e2e/new-capability'), { recursive: true });
    writeFileSync(resolve(directory, 'eng/ci/journeys.json'), '{}');
    writeFileSync(resolve(directory, 'tests/e2e/new-capability/missing.spec.ts'), '');
    assert.throws(() => readRepository(directory), /Every E2E file must have CI ownership/);
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
});

void test('known documentation selects no hosted or native checks', () => {
  const plan = select(['docs/architecture/03-testing-and-performance.md', 'README.md']);
  assert.equal(plan.backend, false);
  assert.deepEqual(plan.webChecks, []);
  assert.deepEqual(plan.testFiles, []);
  assert.deepEqual(plan.matrix.include, []);
});

void test('runtime Markdown selects Help and its Growth consumer without unrelated Hiring journeys', () => {
  const plan = select(['apps/help/src/features/help/content/en/growth/planning.md']);
  assert.equal(plan.backend, false);
  assert.deepEqual(plan.webChecks, ['@umbrine/help']);
  assert.deepEqual(plan.webBuilds, ['@umbrine/help']);
  assert(plan.testFiles.includes('tests/e2e/help.spec.ts'));
  assert(plan.testFiles.includes('tests/e2e/growth-framework.spec.ts'));
  assert(!plan.testFiles.includes('tests/e2e/interviewer-pools.spec.ts'));
  assert(!plan.testFiles.includes('tests/e2e/growth-performance-reviews.spec.ts'));
});

void test('portal changes retain every declared consumer, setup requirement and shared baseline', () => {
  for (const capability of capabilities) {
    const plan = select([`apps/${capability}/src/features/changed.tsx`]);
    for (const [file, journey] of Object.entries(repository.journeys))
      assert.equal(
        plan.testFiles.includes(`tests/e2e/${file}`),
        !!journey.baseline || journey.capabilities.includes(capability),
        `${capability}: ${file}`,
      );
    assert.equal(plan.backend, false);
  }
  const growth = select(['apps/growth/src/features/roadmap/changed.tsx']);
  assert(growth.testFiles.includes('tests/e2e/growth-performance-reviews.spec.ts'));
  assert(!growth.testFiles.includes('tests/e2e/workforce.spec.ts'));
});

void test('backend providers and shared inputs conservatively retain complete runtime coverage', () => {
  for (const path of [
    'src/Modules/Personnel/Umbrine.Personnel/Directory/PersonnelDirectory.cs',
    'src/Modules/Growth/Umbrine.Growth/ConfirmedSkillLevels.cs',
    'src/Umbrine.Server/Http/Authentication.cs',
    'orchestration/e2e/Program.cs',
    'Directory.Packages.props',
    'pnpm-lock.yaml',
    'vendor/gloaming/new-delivery/manifest.json',
    'eng/ci/journeys.json',
    'apps/future-employee/src/new.tsx',
    'new-root/runtime.md',
  ]) {
    const plan = select([path]);
    assert.equal(plan.backend, true, path);
    assert.equal(plan.testFiles.length, Object.keys(repository.journeys).length, path);
    assert.equal(plan.webBuilds.length, capabilities.length, path);
  }
});

void test('shared browser setup and frontend packages expand browsers without rerunning backend policy tests', () => {
  for (const path of [
    'tests/e2e/identity.ts',
    'packages/auth/src/router.ts',
    'packages/ui/src/components/button.tsx',
  ]) {
    const plan = select([path]);
    assert.equal(plan.backend, false);
    assert.equal(plan.testFiles.length, Object.keys(repository.journeys).length);
    assert(plan.webChecks.includes('@umbrine/growth'));
  }
});

void test('edited non-smoke tests run complete files and do not disappear behind the smoke tag', () => {
  const plan = select(['tests/e2e/interviewer-pools.spec.ts']);
  assert(plan.testFiles.includes('tests/e2e/interviewer-pools.spec.ts'));
  assert(plan.testFiles.includes('tests/e2e/authenticated-routes.spec.ts'));
  assert(!plan.testFiles.includes('tests/e2e/growth-roadmap.spec.ts'));
  assert.equal(plan.testFiles.length, 4);
});

void test('adding changed inputs or both sides of a move cannot reduce selected coverage', () => {
  const before = select(['apps/help/src/features/article.tsx']);
  const after = select([
    'apps/help/src/features/article.tsx',
    'apps/growth/src/features/article.tsx',
  ]);
  assert(before.testFiles.every((file) => after.testFiles.includes(file)));
  assert(after.webChecks.includes('@umbrine/help'));
  assert(after.webChecks.includes('@umbrine/growth'));
});

void test('Nx discovers new projects and selects transitive consumers without a package list', () => {
  const directory = mkdtempSync(resolve(tmpdir(), 'umbrine-ci-workspace-'));
  try {
    const writeJson = (path, value) =>
      writeFileSync(resolve(directory, path), JSON.stringify(value));
    mkdirSync(resolve(directory, 'eng/ci'), { recursive: true });
    mkdirSync(resolve(directory, 'tests/e2e'), { recursive: true });
    writeJson('eng/ci/journeys.json', {});
    writeJson('package.json', {
      name: 'ci-fixture',
      private: true,
      workspaces: ['apps/*', 'packages/*'],
      nx: { includedScripts: [] },
    });
    writeJson('nx.json', { useDaemonProcess: false, neverConnectToCloud: true });
    symlinkSync(resolve(root, 'node_modules'), resolve(directory, 'node_modules'), 'dir');
    for (const { path, name, dependencies } of [
      { path: 'apps/growth', name: '@umbrine/growth', dependencies: {} },
      {
        path: 'packages/bridge',
        name: '@umbrine/bridge',
        dependencies: { '@umbrine/growth': 'workspace:*' },
      },
      {
        path: 'apps/consumer',
        name: '@umbrine/consumer',
        dependencies: { '@umbrine/bridge': 'workspace:*' },
      },
    ]) {
      mkdirSync(resolve(directory, path, 'src'), { recursive: true });
      writeJson(`${path}/package.json`, { name, dependencies, scripts: { check: 'tsc' } });
      writeFileSync(resolve(directory, path, 'src/index.ts'), 'export {};');
    }
    const plan = selectChecks({ paths: ['apps/growth/src/index.ts'] }, readRepository(directory));
    assert.deepEqual(plan.webChecks, ['@umbrine/bridge', '@umbrine/consumer', '@umbrine/growth']);
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
});

void test('generated route edits still select their portal checks and browser consumers', () => {
  const plan = select(['apps/help/src/routeTree.gen.ts']);
  assert.deepEqual(plan.webChecks, ['@umbrine/help']);
  assert.deepEqual(plan.webBuilds, ['@umbrine/help']);
  assert(plan.testFiles.includes('tests/e2e/help.spec.ts'));
});

void test('nightly/manual full, manual smoke and post-merge policy remain explicit', () => {
  for (const options of [
    { event: 'schedule' },
    { event: 'workflow_dispatch', suite: 'full' },
    { fallback: 'Missing comparison' },
  ]) {
    const plan = select([], options);
    assert.equal(plan.backend, true);
    assert.equal(plan.testFiles.length, Object.keys(repository.journeys).length);
  }
  const smoke = select([], { event: 'workflow_dispatch', suite: 'smoke' });
  assert(smoke.testFiles.includes('tests/e2e/growth-roadmap.spec.ts'));
  assert(!smoke.testFiles.includes('tests/e2e/interviewer-pools.spec.ts'));
  const missingSmokeBase = select([], {
    event: 'workflow_dispatch',
    suite: 'smoke',
    fallback: 'Missing comparison',
  });
  assert.equal(missingSmokeBase.testFiles.length, Object.keys(repository.journeys).length);
  assert.deepEqual(select(['src/Umbrine.Server/Program.cs'], { event: 'push' }).testFiles, []);
});

void test('declared ownership includes direct portal use, prepared sessions and workforce helpers', () => {
  for (const [file, journey] of Object.entries(repository.journeys)) {
    const source = readFileSync(resolve(root, 'tests/e2e', file), 'utf8');
    const required = new Set(
      [...source.matchAll(/\b(organization|personnel|hiring|growth|operator|help)Origin\b/g)].map(
        (match) => match[1],
      ),
    );
    for (const match of source.matchAll(
      /(?:menuitem', \{ name: '|switchApp\(')(Organization|Personnel|Hiring|Growth|Help|Operator)'/g,
    ))
      required.add(match[1].toLowerCase());
    if (source.includes('fundOrganization')) required.add('operator');
    if (source.includes('eng/browser-review/setup.mjs'))
      for (const value of ['organization', 'personnel', 'hiring', 'growth']) required.add(value);
    for (const value of required)
      assert(journey.capabilities.includes(value), `${file} must include ${value}`);
  }
});

void test('missing comparison history produces full coverage and structured job outputs', () => {
  const directory = mkdtempSync(resolve(tmpdir(), 'umbrine-ci-'));
  try {
    execFileSync(
      process.execPath,
      ['eng/ci/plan.mjs', '--base', 'missing-ci-comparison', '--output', directory],
      {
        cwd: root,
        env: {
          ...process.env,
          GITHUB_EVENT_NAME: 'pull_request',
          GITHUB_ACTIONS: 'true',
          GITHUB_OUTPUT: resolve(directory, 'outputs'),
          GITHUB_STEP_SUMMARY: resolve(directory, 'summary'),
        },
        stdio: 'pipe',
      },
    );
    const plan = JSON.parse(readFileSync(resolve(directory, 'plan.json'), 'utf8'));
    assert.equal(plan.base, null);
    assert.equal(plan.backend, true);
    assert.equal(plan.testFiles.length, Object.keys(repository.journeys).length);
    assert.match(readFileSync(resolve(directory, 'outputs'), 'utf8'), /browser=true/);
    assert.match(readFileSync(resolve(directory, 'summary'), 'utf8'), /Fallback:.*full coverage/);
    assert.deepEqual(
      readFileSync(resolve(directory, 'browser-tests.txt'), 'utf8').trim().split('\n'),
      plan.testFiles.map((file) => file.slice('tests/e2e/'.length)),
    );
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
});

void test('large selections keep full diagnostics in the artifact and a compact job summary', () => {
  const directory = mkdtempSync(resolve(tmpdir(), 'umbrine-ci-summary-'));
  const paths = Array.from({ length: 100 }, (_, index) => `docs/selection-${index}.md`);
  try {
    execFileSync(
      process.execPath,
      ['eng/ci/plan.mjs', '--output', directory, ...paths.flatMap((path) => ['--path', path])],
      {
        cwd: root,
        env: { ...process.env, GITHUB_STEP_SUMMARY: resolve(directory, 'summary') },
        stdio: 'pipe',
      },
    );
    const plan = JSON.parse(readFileSync(resolve(directory, 'plan.json'), 'utf8'));
    assert.deepEqual(
      plan.paths,
      paths.sort((left, right) => left.localeCompare(right)),
    );
    assert.equal(plan.reasons.length, paths.length);
    const summary = readFileSync(resolve(directory, 'summary'), 'utf8');
    assert(summary.length < 1000, 'Job summary must remain compact for large selections');
    assert.match(summary, /100 changed paths/);
    assert.match(summary, /ci-plan/);
    assert(!summary.includes(paths[0]));
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
});
