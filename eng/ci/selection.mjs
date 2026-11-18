import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

export const capabilities = ['organization', 'personnel', 'hiring', 'growth', 'operator', 'help'];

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
  let fallback;
  if (!paths) {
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
      fallback = 'Comparison revision unavailable: full coverage';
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

export function readRepository(root) {
  const journeys = JSON.parse(readFileSync(join(root, 'eng/ci/journeys.json'), 'utf8'));
  const specs = readdirSync(join(root, 'tests/e2e'), { recursive: true })
    .map((file) => file.replaceAll('\\', '/'))
    .filter((file) => file.endsWith('.spec.ts'));
  assert.deepEqual(
    Object.keys(journeys).sort((left, right) => left.localeCompare(right)),
    specs.sort((left, right) => left.localeCompare(right)),
    'Every E2E file must have CI ownership',
  );
  for (const [file, journey] of Object.entries(journeys)) {
    assert(journey.capabilities.length > 0, `Missing capabilities: ${file}`);
    assert(
      journey.capabilities.every((value) => capabilities.includes(value)),
      file,
    );
    assert(!Object.hasOwn(journey, 'baseline') || typeof journey.baseline === 'boolean', file);
    assert(!Object.hasOwn(journey, 'smoke') || typeof journey.smoke === 'boolean', file);
    assert(
      Array.isArray(journey.backend) && journey.backend.length > 0,
      `Missing backend ownership: ${file}`,
    );
  }

  const graph = nx(root, ['graph', '--print']).graph;
  for (const [file, journey] of Object.entries(journeys))
    for (const name of journey.backend)
      assert(graph.nodes[name], `${file}: unknown backend project ${name}`);
  const projects = Object.values(graph.nodes)
    .filter(({ data }) => /^(apps|packages)\//.test(data.root))
    .map(({ name, data }) => ({ name, path: data.root, targets: data.targets ?? {} }));
  assert(projects.length > 0, 'Nx must discover frontend projects');

  return { root, journeys, projects, graph };
}

export function selectChecks(
  { paths, event = 'pull_request', suite = 'affected', fallback, batches = 2 },
  repository,
) {
  assert(['affected', 'full', 'smoke'].includes(suite), 'Unknown CI suite');
  assert(
    Number.isInteger(batches) && batches >= 1 && batches <= 16,
    'Browser batches must be an integer from 1 to 16',
  );
  const { root, journeys, projects } = repository;
  const reasons = [];
  const changedCapabilities = new Set();
  const selectedFiles = new Set();
  const frontendPaths = [];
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
  if (event === 'schedule' || (event === 'workflow_dispatch' && suite !== 'affected'))
    requestFull(`Explicit ${event} ${suite} coverage`);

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

    const spec = path.startsWith('tests/e2e/') ? path.slice('tests/e2e/'.length) : undefined;
    if (spec && Object.hasOwn(journeys, spec)) {
      selectedFiles.add(spec);
      reasons.push(`${path}: complete changed journey`);
      continue;
    }
    if (path.startsWith('tests/e2e/')) {
      requestFull(`${path}: shared browser setup or unclassified test`, false);
      continue;
    }

    const pkg = projects.find((value) => path.startsWith(`${value.path}/`));
    if (pkg && !path.endsWith('/package.json')) {
      frontendPaths.push(path);
      const capability = pkg.path.startsWith('apps/') ? pkg.path.slice('apps/'.length) : undefined;
      if (capabilities.includes(capability)) {
        changedCapabilities.add(capability);
        reasons.push(`${path}: ${capability} consumer journeys`);
      } else {
        requestFull(`${path}: shared frontend or unknown application`, false);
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

  for (const [file, journey] of Object.entries(journeys))
    if (full || journey.capabilities.some((value) => changedCapabilities.has(value)))
      selectedFiles.add(file);

  if (selectedFiles.size > 0)
    for (const [file, journey] of Object.entries(journeys))
      if (journey.baseline) selectedFiles.add(file);

  if (event === 'workflow_dispatch' && suite === 'smoke' && !fallback) {
    selectedFiles.clear();
    for (const [file, journey] of Object.entries(journeys))
      if (journey.smoke) selectedFiles.add(file);
  }
  // Preserve the existing post-merge policy; scheduled/manual full runs are the backstop.
  if (event === 'push') selectedFiles.clear();

  // Project-level selection includes generated-output edits, even when task inputs exclude them.
  const affected = new Set(
    allWeb
      ? projects.map((value) => value.name)
      : frontendPaths.length
        ? nx(root, ['show', 'projects', '--affected', '--stdin', '--json'], frontendPaths)
        : [],
  );
  const webChecks = projects
    .filter((pkg) => affected.has(pkg.name) && pkg.targets.check)
    .map((pkg) => pkg.name)
    .sort((left, right) => left.localeCompare(right));
  const webBuilds = projects
    .filter((pkg) => affected.has(pkg.name) && pkg.targets.build)
    .map((pkg) => pkg.name)
    .sort((left, right) => left.localeCompare(right));
  const testFiles = [...selectedFiles]
    .sort((left, right) => left.localeCompare(right))
    .map((file) => `tests/e2e/${file}`);
  const total = Math.min(batches, testFiles.length);

  return {
    backend,
    webChecks,
    webBuilds,
    testFiles,
    full,
    reasons,
    matrix: {
      include: Array.from({ length: total }, (_, index) => ({
        id: `${index + 1}`,
        shard: `${index + 1}/${total}`,
      })),
    },
  };
}
