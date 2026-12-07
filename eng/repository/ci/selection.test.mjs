import '../git-fixture.mjs';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import test from 'node:test';
import ts from 'typescript';
import { isReleaseProposal, readRepository, selectChecks } from './selection.mjs';

const root = resolve(import.meta.dirname, '../../..');
const repository = readRepository(root, { discoverSmoke: true });
const select = (paths, options = {}) => selectChecks({ paths, ...options }, repository);
const manual = (paths, options = {}) => select(paths, { event: 'workflow_dispatch', ...options });
const allFiles = repository.groups
  .flatMap((group) => group.testFiles)
  .sort((a, b) => a.localeCompare(b));
const smokeFiles = [...new Set(repository.smokeCases.map(({ file }) => file))].sort((a, b) =>
  a.localeCompare(b),
);
const groupNames = (plan) => [...new Set(plan.matrix.include.map(({ group }) => group))];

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
  assert(nodes['Umbrine.BrowserTests'].data.targets.test);
  assert.equal(nodes['@umbrine/help'].data.targets.build.executor, 'nx:run-script');
});

void test('native journey projects share one uncached serial Aspire batch implementation', () => {
  assert.equal(repository.groups.length, 9);
  assert(!repository.graph.nodes['browser-journeys']);
  const common = repository.groups.find((group) => group.tags.includes('suite:baseline'));
  for (const group of repository.groups) {
    const { targets } = repository.graph.nodes[group.name].data;
    assert.deepEqual(Object.keys(targets), ['batch']);
    const target = targets.batch;
    assert.equal(target.cache, false);
    assert.equal(target.parallelism, false);
    assert.match(target.options.command, /dotnet test --project tests\/Umbrine\.BrowserTests\//);
    assert.equal(target.options.env.Playwright__Test, `${group.group}/`);
    assert(target.dependsOn.some(({ projects }) => projects.includes('Umbrine.BrowserTests')));
    if (group !== common)
      assert(
        repository.graph.dependencies[common.name].some(({ target }) => target === group.name),
      );
  }
});

void test('named projects partition the complete inventory and can shard independently', () => {
  const paths = ['src/Umbrine.Server/Program.cs'];
  for (const shardsPerGroup of [1, 2, 4, 16]) {
    const plan = select(paths, { event: 'workflow_dispatch', suite: 'full', shardsPerGroup });
    assert.deepEqual(plan.testFiles, allFiles);
    assert.deepEqual(
      groupNames(plan),
      repository.groups.map(({ group }) => group),
    );
    for (const group of repository.groups) {
      const batches = plan.matrix.include.filter((batch) => batch.project === group.name);
      const total = Math.min(shardsPerGroup, group.testFiles.length);
      assert.deepEqual(
        batches.map(({ shard }) => shard),
        Array.from({ length: total }, (_, i) => `${i + 1}/${total}`),
      );
      for (const batch of batches) assert.deepEqual(batch.testFiles, group.testFiles);
    }
  }
  assert.deepEqual(select(['README.md'], { shardsPerGroup: 4 }).matrix.include, []);
  for (const shardsPerGroup of [0, 17, 1.5, NaN])
    assert.throws(() => select(paths, { shardsPerGroup }), /Shards per group/);
});

void test('portal PRs type-check affected apps without production builds or hosted journeys', () => {
  for (const portal of [
    'organization',
    'personnel',
    'hiring',
    'growth',
    'employee',
    'operator',
    'help',
  ]) {
    const plan = select([`apps/${portal}/src/features/changed.tsx`]);
    assert.equal(plan.backend, false);
    assert.equal(plan.backendSmoke, false);
    assert.equal(plan.releaseBuild, false);
    assert(plan.webChecks.includes(`@umbrine/${portal}`));
    assert.deepEqual(plan.webBuilds, []);
    assert.deepEqual(plan.testFiles, []);
  }
  const plan = select(['apps/help/src/features/help/content/en/growth/planning.md']);
  assert.deepEqual(plan.webChecks, ['@umbrine/help']);
});

void test('shared package and generated-route changes use native transitive consumers', () => {
  const assistant = manual(['packages/assistant/src/AssistantTimeline.tsx']);
  assert.deepEqual(groupNames(assistant), [
    'common',
    'cross-portal',
    'growth',
    'help',
    'hiring',
    'personnel',
  ]);
  assert.equal(assistant.backend, false);
  const generated = manual(['apps/help/src/routeTree.gen.ts']);
  assert.deepEqual(generated.webChecks, ['@umbrine/help']);
  assert.deepEqual(groupNames(generated), ['common', 'cross-portal', 'growth', 'help']);
});

void test('native affected batch tasks cover generated routes, shared helpers and backend changes', () => {
  const directory = mkdtempSync(resolve(tmpdir(), 'umbrine-native-tasks-'));
  try {
    for (const { path, expected } of [
      {
        path: 'apps/help/src/routeTree.gen.ts',
        expected: ['common', 'cross-portal', 'growth', 'help'],
      },
      { path: 'tests/e2e/hiring/interviewer-pools.spec.ts', expected: ['common', 'hiring'] },
      { path: 'tests/e2e/tsconfig.json', expected: repository.groups.map(({ group }) => group) },
      {
        path: 'src/Modules/Personnel/Umbrine.Personnel/Changed.cs',
        expected: repository.groups.map(({ group }) => group),
      },
    ]) {
      const graphPath = resolve(directory, 'tasks.json');
      execFileSync(
        process.execPath,
        [
          fileURLToPath(import.meta.resolve('nx/bin/nx.js')),
          'affected',
          '--target=batch',
          `--files=${path}`,
          `--graph=${graphPath}`,
        ],
        { cwd: root, stdio: 'pipe' },
      );
      const graph = JSON.parse(readFileSync(graphPath, 'utf8'));
      const actual = Object.values(graph.tasks.tasks)
        .filter(({ target }) => target.target === 'batch')
        .map(({ target }) => target.project.slice('e2e-'.length))
        .sort((a, b) => a.localeCompare(b));
      assert.deepEqual(actual, expected, path);
    }
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
});

void test('changed journeys trigger complete affected projects only on demand', () => {
  const paths = ['tests/e2e/hiring/interviewer-pools.spec.ts'];
  const pr = select(paths);
  const affected = manual(paths);
  for (const plan of [pr, affected]) {
    assert.equal(plan.backend, false);
    assert.deepEqual(plan.webChecks, []);
  }
  assert.deepEqual(pr.testFiles, []);
  assert.equal(pr.releaseBuild, false);
  assert.equal(affected.releaseBuild, true);
  assert.deepEqual(groupNames(affected), ['common', 'hiring']);
  assert(affected.testFiles.includes(paths[0]));
  assert(affected.testFiles.includes('tests/e2e/hiring/openings.spec.ts'));
});

void test('frontend test changes cannot mask an affected journey project', () => {
  const plan = manual([
    'tests/frontend/session.test.ts',
    'tests/e2e/hiring/interviewer-pools.spec.ts',
  ]);
  assert.deepEqual(groupNames(plan), ['common', 'hiring']);
  assert.equal(plan.webChecks.length, repository.projects.filter((p) => p.targets.check).length);
});

void test('automatic backend, configuration and unknown changes select Debug smoke without Release', () => {
  for (const path of [
    'src/Modules/Personnel/Umbrine.Personnel/Persistence/Migrations/new.cs',
    'src/Modules/Growth/Umbrine.Growth/ConfirmedSkillLevels.cs',
    'src/Umbrine.Server/Http/Authentication.cs',
    'orchestration/e2e/Program.cs',
    'apps/hiring/vite.config.ts',
    'Directory.Packages.props',
    'pnpm-lock.yaml',
    'NuGet.Config',
    'eng/repository/ci/selection.mjs',
    'apps/future-employee/src/new.tsx',
    'new-root/runtime.md',
  ]) {
    const plan = select([path]);
    assert.equal(plan.backend, false, path);
    assert.equal(plan.backendSmoke, true, path);
    assert.equal(plan.releaseBuild, false, path);
    assert.deepEqual(plan.testFiles, [], path);
    assert.deepEqual(plan.webBuilds, [], path);
  }
});

void test('shared browser helpers select all projects without backend policy tests', () => {
  for (const path of ['tests/e2e/identity.ts', 'tests/e2e/verify-environment.ts']) {
    const plan = manual([path]);
    assert.equal(plan.backend, false);
    assert.deepEqual(plan.testFiles, allFiles);
  }
});

void test('known documentation needs no hosted or native checks', () => {
  const plan = select(['docs/architecture/03-testing-and-performance.md', 'README.md']);
  assert.equal(plan.backend, false);
  assert.deepEqual(plan.webChecks, []);
  assert.deepEqual(plan.testFiles, []);
});

void test('adding changed inputs or both sides of a move cannot reduce coverage', () => {
  const before = manual(['apps/help/src/features/article.tsx']);
  const after = manual([
    'apps/help/src/features/article.tsx',
    'apps/growth/src/features/article.tsx',
  ]);
  assert(before.testFiles.every((file) => after.testFiles.includes(file)));
  const moved = manual([
    'tests/e2e/hiring/interviewer-pools.spec.ts',
    'tests/e2e/personnel/interviewer-pools.spec.ts',
  ]);
  assert.deepEqual(groupNames(moved), ['common', 'hiring', 'personnel']);
});

void test('extended coverage is isolated from ready PR and main push plans', () => {
  const full = manual([], { suite: 'full' });
  assert.equal(full.backend, true);
  assert.equal(full.releaseBuild, true);
  assert.deepEqual(full.testFiles, allFiles);
  const smoke = manual([], { suite: 'smoke' });
  assert.deepEqual(groupNames(smoke), ['common', 'growth', 'help', 'hiring', 'personnel']);
  assert.deepEqual(smoke.testFiles, smokeFiles);
  assert.deepEqual(
    select([], { event: 'workflow_dispatch', suite: 'smoke', fallback: 'Missing history' })
      .testFiles,
    smokeFiles,
  );
  const scheduled = select([], { event: 'schedule', suite: 'full' });
  assert.deepEqual(scheduled, { ...full, reasons: ['Explicit schedule full coverage'] });
  for (const event of ['pull_request', 'push']) {
    const plan = select([], { event, suite: 'full', fallback: 'Missing history' });
    assert.equal(plan.releaseBuild, false);
    assert.equal(plan.backendSmoke, true);
    assert.deepEqual(plan.testFiles, []);
  }
});

void test('only the ready same-repository release PR requests full PR validation', () => {
  const proposal = {
    draft: false,
    base: { ref: 'main', repo: { full_name: 'oxface/umbrine' } },
    head: {
      ref: 'release-please--branches--main--components--umbrine',
      repo: { full_name: 'oxface/umbrine' },
    },
  };
  const eligible = (pull, event = 'pull_request') =>
    isReleaseProposal(event, 'oxface/umbrine', pull);
  assert(eligible(proposal));
  assert(!eligible(proposal, 'push'));
  for (const pull of [
    { ...proposal, draft: true },
    { ...proposal, head: { ...proposal.head, repo: { full_name: 'fork/umbrine' } } },
    { ...proposal, head: { ...proposal.head, ref: 'feat/ordinary-pr' } },
    { ...proposal, base: { ...proposal.base, ref: 'maintenance' } },
  ])
    assert(!eligible(pull));

  const paths = ['Version.props', '.release-please-manifest.json', 'CHANGELOG.md'];
  const expected = manual(paths, { suite: 'full' });
  const plan = select(paths, { suite: 'full', releasePr: true });
  assert.deepEqual({ ...plan, reasons: expected.reasons }, expected);
  assert.throws(() => select(paths, { suite: 'affected', releasePr: true }));
  assert.throws(() => select(paths, { event: 'push', suite: 'full', releasePr: true }));
});

void test('lock-repair CI dispatch preserves automatic checks without Release or hosted journeys', () => {
  for (const paths of [
    ['Directory.Packages.props'],
    ['src/Umbrine.Server/packages.lock.json'],
    ['pnpm-lock.yaml'],
  ]) {
    assert.deepEqual(select(paths, { event: 'workflow_dispatch', suite: 'ci' }), select(paths));
  }
  assert.deepEqual(
    select([], { event: 'workflow_dispatch', suite: 'ci', fallback: 'Missing history' }),
    select([], { fallback: 'Missing history' }),
  );
});

void test('evaluation presets retain explicit provider-call budgets', () => {
  const targets = repository.graph.nodes.repository.data.targets;
  assert(
    targets['evals-smoke'].configurations['candidate-briefs'].args.includes(
      'Evaluation__MaxCalls=2',
    ),
  );
  assert(
    targets['evals-regression'].configurations['opening-types'].args.includes(
      'Evaluation__MaxCalls=153',
    ),
  );
  for (const name of ['evals-offline', 'evals-smoke', 'evals-regression', 'evals-calibrate'])
    assert.equal(targets[name].cache, false);
});

function fixtureWorkspace() {
  const directory = mkdtempSync(resolve(tmpdir(), 'umbrine-ci-workspace-'));
  const write = (path, value) => {
    mkdirSync(resolve(directory, path, '..'), { recursive: true });
    writeFileSync(
      resolve(directory, path),
      typeof value === 'string' ? value : JSON.stringify(value),
    );
  };
  write('nx.json', { useDaemonProcess: false, neverConnectToCloud: true });
  write('package.json', {
    name: 'ci-fixture',
    private: true,
    workspaces: ['apps/*', 'packages/*'],
    nx: { includedScripts: [] },
  });
  symlinkSync(resolve(root, 'node_modules'), resolve(directory, 'node_modules'), 'dir');
  write('tests/e2e/common/project.json', {
    name: 'e2e-common',
    tags: ['type:e2e', 'suite:baseline'],
    implicitDependencies: ['@umbrine/growth', '@umbrine/consumer'],
    targets: { batch: {} },
  });
  write('tests/e2e/common/fixture.spec.ts', 'export {};');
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
    write(`${path}/package.json`, { name, dependencies, scripts: { check: 'tsc' } });
    write(`${path}/src/index.ts`, 'export {};');
  }
  return { directory, write };
}

void test('new frontend projects and transitive E2E consumers are discovered by Nx', () => {
  const { directory } = fixtureWorkspace();
  try {
    const plan = selectChecks(
      { paths: ['apps/growth/src/index.ts'], event: 'workflow_dispatch' },
      readRepository(directory),
    );
    assert.deepEqual(plan.webChecks, ['@umbrine/bridge', '@umbrine/consumer', '@umbrine/growth']);
    assert.deepEqual(groupNames(plan), ['common']);
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
});

void test('specs outside an E2E project and unowned new portals fail inventory validation', () => {
  const { directory, write } = fixtureWorkspace();
  try {
    write('tests/e2e/unowned/new.spec.ts', 'export {};');
    assert.throws(() => readRepository(directory), /Every E2E file must belong/);
    rmSync(resolve(directory, 'tests/e2e/unowned'), { recursive: true });
    write('apps/future/package.json', { name: '@umbrine/future', scripts: { check: 'tsc' } });
    assert.throws(() => readRepository(directory), /Portal has no E2E project dependency/);
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
});
// Inventory guard only: production selection uses native Nx project dependencies.
function requiredUiPortals(source, file) {
  const tree = ts.createSourceFile(file, source, ts.ScriptTarget.Latest, true, ts.ScriptKind.TS);
  const bindings = new Map();
  const bind = (name, value) => {
    if (ts.isIdentifier(name)) bindings.set(name.text, [...(bindings.get(name.text) ?? []), value]);
    else
      for (const element of name.elements)
        if (ts.isBindingElement(element)) bind(element.name, value);
  };
  const inventory = (node) => {
    if (ts.isVariableDeclaration(node) && node.initializer) bind(node.name, node.initializer);
    if (ts.isForOfStatement(node) && ts.isVariableDeclarationList(node.initializer))
      for (const declaration of node.initializer.declarations)
        bind(declaration.name, node.expression);
    ts.forEachChild(node, inventory);
  };
  inventory(tree);
  const required = new Set();
  const references = (node, visiting = new Set()) => {
    // Data fields in a URL (for example a slug read through another API) are not UI dependencies.
    if (ts.isPropertyAccessExpression(node)) return;
    if (ts.isIdentifier(node)) {
      const match =
        /^(organization|personnel|hiring|growth|employee|projects|operator|help)Origin$/.exec(
          node.text,
        );
      if (match) required.add(match[1]);
      if (bindings.has(node.text) && !visiting.has(node.text)) {
        const next = new Set([...visiting, node.text]);
        for (const value of bindings.get(node.text)) references(value, next);
      }
    }
    ts.forEachChild(node, (child) => references(child, visiting));
  };
  const visit = (node) => {
    if (ts.isCallExpression(node)) {
      const name = ts.isPropertyAccessExpression(node.expression)
        ? node.expression.name.text
        : node.expression.getText(tree);
      if (['goto', 'expectScreen', 'expectAddress'].includes(name)) {
        for (const argument of node.arguments) references(argument);
        if (
          name === 'goto' &&
          node.arguments[0] &&
          ts.isStringLiteral(node.arguments[0]) &&
          node.arguments[0].text.startsWith('/')
        )
          required.add('organization');
      }
    }
    ts.forEachChild(node, visit);
  };
  visit(tree);
  for (const match of source.matchAll(
    /(?:menuitem', \{ name: '|switchApp\(')(Organization|Personnel|Hiring|Growth|Employee|Help|Operator)'/g,
  ))
    required.add(match[1].toLowerCase());
  if (source.includes('fundOrganization') || source.includes('signInWorkforce'))
    required.add('operator');
  if (source.includes('createOrganization')) required.add('organization');
  if (source.includes('eng/browser-review/setup.mjs')) {
    const fixture = /UMBRINE_REVIEW_FIXTURE_PORTAL: '(organization|personnel|hiring|growth)'/.exec(
      source,
    );
    for (const portal of fixture ? [fixture[1]] : ['organization', 'personnel', 'hiring', 'growth'])
      required.add(portal);
  }
  return required;
}

void test('Nx project dependencies cover actual UI navigation and fixture authentication', () => {
  for (const group of repository.groups) {
    const dependencies = repository.graph.dependencies[group.name].map(({ target }) => target);
    for (const file of group.testFiles) {
      const source = readFileSync(resolve(root, file), 'utf8');
      for (const portal of requiredUiPortals(source, file))
        assert(dependencies.includes(`@umbrine/${portal}`), `${file} needs ${portal}`);
      if (source.includes('@smoke')) assert(group.tags.includes('suite:smoke'));
    }
  }
});

void test('manually requested smoke writes exact browser test lists and job outputs', () => {
  const directory = mkdtempSync(resolve(tmpdir(), 'umbrine-ci-'));
  try {
    execFileSync(
      process.execPath,
      [
        'eng/repository/ci/plan.mjs',
        '--event',
        'workflow_dispatch',
        '--suite',
        'smoke',
        '--base',
        'missing-ci-comparison',
        '--output',
        directory,
      ],
      {
        cwd: root,
        env: {
          ...process.env,
          GITHUB_ACTIONS: 'true',
          GITHUB_EVENT_NAME: 'push',
          GITHUB_OUTPUT: resolve(directory, 'outputs'),
          GITHUB_STEP_SUMMARY: resolve(directory, 'summary'),
        },
        stdio: 'pipe',
      },
    );
    const plan = JSON.parse(readFileSync(resolve(directory, 'plan.json'), 'utf8'));
    assert.equal(plan.base, null);
    assert.equal(plan.backend, true);
    assert.deepEqual(plan.testFiles, smokeFiles);
    for (const batch of plan.matrix.include)
      assert.deepEqual(
        readFileSync(resolve(root, batch.testList), 'utf8').trim().split('\n'),
        repository.smokeCases
          .filter(({ file }) => batch.testFiles.includes(file))
          .map(({ selector }) => selector),
      );
    const outputs = readFileSync(resolve(directory, 'outputs'), 'utf8');
    const matrix = outputs.split('\n').find((line) => line.startsWith('matrix='));
    assert.deepEqual(JSON.parse(matrix.slice('matrix='.length)), {
      include: plan.matrix.include.map(({ id, project, shard, testList }) => ({
        id,
        project,
        shard,
        testList,
      })),
    });
    assert.match(readFileSync(resolve(directory, 'summary'), 'utf8'), /Groups:.*common/);
    assert.match(readFileSync(resolve(directory, 'summary'), 'utf8'), /Fallback:.*full coverage/);
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
});

void test('large selections retain full diagnostics in the artifact and a compact summary', () => {
  const directory = mkdtempSync(resolve(tmpdir(), 'umbrine-ci-summary-'));
  const paths = Array.from({ length: 100 }, (_, i) => `docs/selection-${i}.md`);
  try {
    execFileSync(
      process.execPath,
      [
        'eng/repository/ci/plan.mjs',
        '--event',
        'push',
        '--output',
        directory,
        ...paths.flatMap((path) => ['--path', path]),
      ],
      {
        cwd: root,
        env: {
          ...process.env,
          GITHUB_OUTPUT: '',
          GITHUB_STEP_SUMMARY: resolve(directory, 'summary'),
        },
        stdio: 'pipe',
      },
    );
    const summary = readFileSync(resolve(directory, 'summary'), 'utf8');
    assert(summary.length < 1000);
    assert.match(summary, /100 changed paths/);
    assert.match(summary, /ci-plan/);
    assert(!summary.includes(paths[0]));
    assert.equal(
      JSON.parse(readFileSync(resolve(directory, 'plan.json'), 'utf8')).reasons.length,
      paths.length,
    );
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
});
