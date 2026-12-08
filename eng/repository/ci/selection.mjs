import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { readdirSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

// The ready same-repository Release Please PR is the release PR. Its CI selects the full suite;
// merging it publishes the release without another validation run.
function isReleaseBranch(repository, pull) {
  return (
    repository === 'oxface/umbrine' &&
    pull?.base?.ref === 'main' &&
    pull.base.repo?.full_name === repository &&
    pull.head?.ref === 'release-please--branches--main--components--umbrine' &&
    pull.head.repo?.full_name === repository
  );
}

export function isReleaseProposal(event, repository, pull) {
  return event === 'pull_request' && pull?.draft === false && isReleaseBranch(repository, pull);
}

export function readChanges(
  root,
  { base, event = 'pull_request', paths, includeWorktree = false },
) {
  const git = (...args) =>
    execFileSync('git', args, {
      cwd: root,
      encoding: 'utf8',
      stdio: ['ignore', 'pipe', 'pipe'],
    });
  const head = git('rev-parse', 'HEAD').trim();
  const compareRevisions = !paths;
  let fallback;
  if (compareRevisions) {
    paths = [];
    try {
      if (!base || /^0+$/.test(base)) throw new Error('No comparison revision');
      base = git('rev-parse', '--verify', `${base}^{commit}`).trim();
      if (event === 'push') {
        if (base === head) throw new Error('Successful comparison must precede the current push');
        git('merge-base', '--is-ancestor', base, head);
      }
      base = git('merge-base', base, head).trim();
      paths = git('diff', '--name-only', '--no-renames', '-z', base, head)
        .split('\0')
        .filter(Boolean);
      if (includeWorktree) {
        paths.push(
          ...git('diff', '--name-only', '--no-renames', '-z', 'HEAD').split('\0').filter(Boolean),
        );
        paths.push(
          ...git('ls-files', '--others', '--exclude-standard', '-z').split('\0').filter(Boolean),
        );
      }
    } catch {
      base = null;
      fallback = 'Comparison revision unavailable: full coverage for the selected policy';
    }
  }
  return { head, base: base ?? null, paths, fallback };
}

function nx(root, args, paths) {
  return JSON.parse(
    execFileSync(process.execPath, [fileURLToPath(import.meta.resolve('nx/bin/nx.js')), ...args], {
      cwd: root,
      input: paths?.join('\n'),
      encoding: 'utf8',
      maxBuffer: 4 * 1024 * 1024,
      stdio: ['pipe', 'pipe', 'pipe'],
    }),
  );
}

export function readBrowserFiles(root) {
  return readdirSync(join(root, 'tests/e2e'), { recursive: true })
    .map((file) => `tests/e2e/${file.replaceAll('\\', '/')}`)
    .filter((file) => file.endsWith('.spec.ts'));
}

export function readRepository(root, { discoverSmoke = false } = {}) {
  const graph = nx(root, ['graph', '--print']).graph;
  const nodes = Object.values(graph.nodes);
  const projects = nodes
    .filter(({ data }) => /^(apps|packages)\//.test(data.root))
    .map(({ name, data }) => ({ name, path: data.root, targets: data.targets ?? {} }));
  const specs = readBrowserFiles(root);
  const groups = nodes
    .filter(({ data }) => data.tags?.includes('type:e2e'))
    .map(({ name, data }) => ({
      name,
      path: data.root,
      group: data.root.split('/').at(-1),
      tags: data.tags,
      testFiles: specs
        .filter((file) => file.startsWith(`${data.root}/`))
        .sort((left, right) => left.localeCompare(right)),
    }))
    .sort((left, right) => left.group.localeCompare(right.group));
  for (const file of specs)
    assert.equal(
      groups.filter((group) => file.startsWith(`${group.path}/`)).length,
      1,
      `Every E2E file must belong to one Nx project: ${file}`,
    );
  for (const group of groups) {
    assert.equal(
      group.path,
      `tests/e2e/${group.group}`,
      'Journey projects must own a group directory',
    );
    assert.equal(group.name, `e2e-${group.group}`, 'Journey project name must match its directory');
    assert(group.testFiles.length > 0, `Empty journey project: ${group.name}`);
  }
  assert.equal(groups.filter((group) => group.tags.includes('suite:baseline')).length, 1);
  assert(projects.length > 0, 'Nx must discover frontend projects');
  for (const project of projects.filter((value) => value.path.startsWith('apps/')))
    assert(
      groups.some((group) =>
        graph.dependencies[group.name].some(({ target }) => target === project.name),
      ),
      `Portal has no E2E project dependency: ${project.name}`,
    );
  return { root, groups, projects, graph, smokeCases: discoverSmoke ? readSmokeCases(root) : null };
}

function readSmokeCases(root) {
  // Listing loads suite definitions without starting the AppHost or running global setup.
  const env = { ...process.env };
  for (const resource of [
    'ORGANIZATION',
    'PERSONNEL',
    'MAIL',
    'OPERATOR',
    'HIRING',
    'GROWTH',
    'EMPLOYEE',
    'PROJECTS',
    'HELP',
  ])
    env[`UMBRINE_E2E_${resource}_ORIGIN`] = 'https://127.0.0.1:1';
  const { suites } = JSON.parse(
    execFileSync(
      process.execPath,
      [
        fileURLToPath(import.meta.resolve('@playwright/test/cli')),
        'test',
        '--list',
        '--reporter=json',
      ],
      { cwd: root, env, encoding: 'utf8', maxBuffer: 4 * 1024 * 1024 },
    ),
  );
  const cases = [];
  const visit = (suite, parents) => {
    for (const spec of suite.specs ?? []) {
      if (!spec.tags.includes('smoke')) continue;
      const file = spec.file.replaceAll('\\', '/');
      for (const test of spec.tests)
        cases.push({
          file: `tests/e2e/${file}`,
          id: `${spec.id}:${test.projectName}`,
          selector: [`[${test.projectName}]`, file, ...parents, spec.title].join(' › '),
        });
    }
    for (const child of suite.suites ?? []) visit(child, [...parents, child.title]);
  };
  for (const suite of suites) visit(suite, []);
  assert(cases.length > 0, 'Playwright must discover at least one smoke test');
  return cases;
}

export function selectChecks(
  {
    paths,
    event = 'pull_request',
    suite = 'affected',
    fallback,
    releasePr = false,
    shardsPerGroup = 1,
  },
  repository,
) {
  assert(['affected', 'full', 'smoke', 'ci'].includes(suite), 'Unknown CI suite');
  assert(
    Number.isInteger(shardsPerGroup) && shardsPerGroup >= 1 && shardsPerGroup <= 16,
    'Shards per group must be an integer from 1 to 16',
  );
  const { root, groups, projects, smokeCases } = repository;
  if (releasePr) assert(suite === 'full' && event === 'pull_request', 'Invalid release PR policy');

  const extended =
    releasePr || ((event === 'workflow_dispatch' || event === 'schedule') && suite !== 'ci');
  const smokeOnly = extended && suite === 'smoke';
  const reasons = [];
  const changedPaths = [];
  let backend = false;
  let allWeb = false;
  let full = false;

  const requestFull = (reason, includeBackend = true) => {
    full = true;
    allWeb = true;
    backend ||= includeBackend;
    reasons.push(reason);
  };
  if (fallback) requestFull(fallback);
  if (extended && suite !== 'affected') requestFull(`Explicit ${event} ${suite} coverage`);

  for (const path of [...new Set(paths)].sort((left, right) => left.localeCompare(right))) {
    assert(
      !path.startsWith('/') && !path.split('/').includes('..'),
      'Paths must be repository-relative',
    );
    if (
      path.startsWith('docs/') ||
      path === 'README.md' ||
      path === 'AGENTS.md' ||
      path.endsWith('/AGENTS.md')
    ) {
      reasons.push(`${path}: repository/documentation checks`);
      continue;
    }

    if (groups.some((group) => path.startsWith(`${group.path}/`))) {
      changedPaths.push(path);
      reasons.push(`${path}: Nx affected journey projects`);
      continue;
    }
    if (path.startsWith('tests/e2e/')) {
      requestFull(`${path}: shared browser setup or unclassified test`, false);
      continue;
    }

    const pkg = projects.find((value) => path.startsWith(`${value.path}/`));
    if (pkg && !path.endsWith('/package.json')) {
      changedPaths.push(path);
      if (pkg.path.startsWith('apps/') && !path.startsWith(`${pkg.path}/src/`)) {
        requestFull(`${path}: portal build or hosting configuration`);
      } else {
        reasons.push(`${path}: Nx affected frontend consumers`);
      }
      continue;
    }
    if (path.startsWith('tests/frontend/')) {
      allWeb = true;
      reasons.push(`${path}: frontend checks`);
      continue;
    }

    // Backend implementations, contracts, migrations, hosting, dependencies and unknown
    // inputs retain complete coverage until their semantic ownership is accepted.
    requestFull(`${path}: backend, tooling, dependency or unknown input`);
  }

  const affected = new Set(
    changedPaths.length && !full
      ? nx(root, ['show', 'projects', '--affected', '--stdin', '--json'], changedPaths)
      : [],
  );
  let selectedGroups = extended ? groups.filter((group) => full || affected.has(group.name)) : [];
  if (smokeOnly) {
    assert(smokeCases, 'Smoke coverage requires the Playwright inventory');
    selectedGroups = selectedGroups
      .map((group) => {
        const cases = smokeCases.filter(({ file }) => group.testFiles.includes(file));
        return {
          ...group,
          testFiles: [...new Set(cases.map(({ file }) => file))],
          smokeCases: cases,
        };
      })
      .filter((group) => group.smokeCases.length > 0);
  }
  const webChecks = projects
    .filter((pkg) => (allWeb || affected.has(pkg.name)) && pkg.targets.check)
    .map((pkg) => pkg.name)
    .sort((left, right) => left.localeCompare(right));
  const webBuilds = projects
    .filter((pkg) => extended && (allWeb || affected.has(pkg.name)) && pkg.targets.build)
    .map((pkg) => pkg.name)
    .sort((left, right) => left.localeCompare(right));
  const testFiles = selectedGroups
    .flatMap((group) => group.testFiles)
    .sort((left, right) => left.localeCompare(right));
  const matrix = { include: [] };
  for (const { name, group, testFiles: files, smokeCases: cases } of selectedGroups) {
    const total = Math.min(shardsPerGroup, files.length);
    for (let index = 0; index < total; index++)
      matrix.include.push({
        id: total === 1 ? group : `${group}-${index + 1}-of-${total}`,
        project: name,
        group,
        shard: `${index + 1}/${total}`,
        testFiles: files,
        ...(smokeOnly ? { smokeCases: cases } : {}),
      });
  }

  return {
    backend: extended && backend,
    backendSmoke: !extended && backend,
    releaseBuild: extended && (backend || testFiles.length > 0),
    webChecks,
    webBuilds,
    testFiles,
    smokeOnly,
    full,
    reasons,
    matrix,
  };
}
