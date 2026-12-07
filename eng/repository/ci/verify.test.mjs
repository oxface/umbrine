import '../git-fixture.mjs';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { resolve } from 'node:path';
import test from 'node:test';
import { verifyBrowserResults, verifyJobs } from './verify.mjs';

const plan = {
  id: 'plan-id',
  head: 'revision',
  releaseBuild: true,
  testFiles: ['tests/e2e/a.spec.ts', 'tests/e2e/b.spec.ts'],
  matrix: {
    include: [
      {
        id: 'common',
        group: 'common',
        shard: '1/1',
        testList: 'lists/common.txt',
        testFiles: ['tests/e2e/a.spec.ts'],
      },
      {
        id: 'hiring',
        group: 'hiring',
        shard: '1/1',
        testList: 'lists/hiring.txt',
        testFiles: ['tests/e2e/b.spec.ts'],
      },
    ],
  },
};
const report = (file, current) => ({
  config: {
    workers: 1,
    forbidOnly: true,
    projects: [{ retries: 0, repeatEach: 1 }],
    shard: { current: 1, total: 1 },
    metadata: {
      environment: {
        revision: plan.head,
        selection: {
          ciPlan: plan.id,
          arguments: ['test', '--test-list', plan.matrix.include[current - 1].testList],
        },
      },
    },
  },
  errors: [],
  suites: [
    {
      specs: [
        {
          id: file,
          file,
          title: 'Business journey',
          tests: [
            {
              projectName: 'chromium',
              expectedStatus: 'passed',
              status: 'expected',
              results: [{ status: 'passed' }],
            },
          ],
        },
      ],
    },
  ],
});
const reports = () => [report('a.spec.ts', 1), report('b.spec.ts', 2)];

void test('named groups with identical shard numbers reconcile complete passing cases', () => {
  assert.deepEqual(verifyBrowserResults(plan, reports()), { files: 2, tests: 2, batches: 2 });
});

void test('smoke coverage requires each planned case even when another case from its file passes', () => {
  const smoke = structuredClone({ ...plan, smokeOnly: true });
  smoke.matrix.include[0].smokeCases = [{ id: 'a.spec.ts:chromium' }, { id: 'second:chromium' }];
  smoke.matrix.include[1].smokeCases = [{ id: 'b.spec.ts:chromium' }];
  const selected = reports();
  assert.throws(() => verifyBrowserResults(smoke, selected), /Selected smoke cases are missing/);

  const specs = selected[0].suites[0].specs;
  specs.push({ ...specs[0], id: 'second' });
  assert.deepEqual(verifyBrowserResults(smoke, selected), { files: 2, tests: 3, batches: 2 });

  specs.push({ ...specs[0], id: 'manual-only' });
  assert.throws(() => verifyBrowserResults(smoke, selected), /Unplanned smoke case/);
});

void test('missing, duplicate, unrelated and stale batch reports cannot produce green coverage', () => {
  assert.throws(() => verifyBrowserResults(plan, [report('a.spec.ts', 1)]), /Every planned/);
  assert.throws(
    () => verifyBrowserResults(plan, [report('a.spec.ts', 1), report('b.spec.ts', 1)]),
    /Duplicate browser batch/,
  );
  assert.throws(
    () => verifyBrowserResults(plan, [report('a.spec.ts', 1), report('other.spec.ts', 2)]),
    /Unplanned browser/,
  );
  assert.throws(
    () => verifyBrowserResults(plan, [report('a.spec.ts', 1), report('a.spec.ts', 2)]),
    /Unplanned browser/,
  );
  for (const field of ['ciPlan', 'revision']) {
    const values = reports();
    if (field === 'ciPlan') values[1].config.metadata.environment.selection.ciPlan = 'old';
    else values[1].config.metadata.environment.revision = 'old';
    assert.throws(() => verifyBrowserResults(plan, values), /another/);
  }
});

void test('group identity rejects swapped, missing and unknown test lists', () => {
  const swapped = reports();
  swapped[0].config.metadata.environment.selection.arguments[2] = 'lists/hiring.txt';
  swapped[1].config.metadata.environment.selection.arguments[2] = 'lists/common.txt';
  assert.throws(() => verifyBrowserResults(plan, swapped), /Unplanned browser/);
  for (const arguments_ of [[], ['--test-list', 'unknown.txt']]) {
    const values = reports();
    values[0].config.metadata.environment.selection.arguments = arguments_;
    assert.throws(() => verifyBrowserResults(plan, values), /planned test list|Unexpected browser/);
  }
});

void test('shards within a group cannot replay the same test or overlap another group', () => {
  const sharded = {
    ...plan,
    matrix: {
      include: [1, 2].map((index) => ({
        id: `hiring-${index}`,
        group: 'hiring',
        shard: `${index}/2`,
        testList: 'lists/hiring.txt',
        testFiles: plan.testFiles,
      })),
    },
  };
  const values = reports();
  for (const [index, value] of values.entries()) {
    value.config.shard = { current: index + 1, total: 2 };
    value.config.metadata.environment.selection.arguments = [
      'test',
      '--test-list',
      'lists/hiring.txt',
    ];
  }
  assert.deepEqual(verifyBrowserResults(sharded, values), { files: 2, tests: 2, batches: 2 });
  values[1].suites = values[0].suites;
  assert.throws(() => verifyBrowserResults(sharded, values), /Duplicate browser test/);
  const overlapping = structuredClone(plan);
  overlapping.matrix.include[1].testFiles.push(plan.testFiles[0]);
  assert.throws(() => verifyBrowserResults(overlapping, reports()), /multiple groups/);
});

void test('interrupted, skipped, expected-failing and retried cases are not passing coverage', () => {
  const mutations = [
    (value) => value.errors.push({ message: 'Suite timeout' }),
    (value) => {
      value.suites[0].specs = [];
    },
    (value) => {
      value.suites[0].specs[0].tests[0].status = 'skipped';
    },
    (value) => {
      value.suites[0].specs[0].tests[0].expectedStatus = 'failed';
    },
    (value) => {
      value.suites[0].specs[0].tests[0].results = [{ status: 'failed' }, { status: 'passed' }];
    },
    (value) => {
      value.config.workers = 2;
    },
    (value) => {
      value.config.metadata.environment.selection.arguments.push('--grep', '@smoke');
    },
  ];
  for (const mutate of mutations) {
    const values = reports();
    mutate(values[1]);
    assert.throws(() => verifyBrowserResults(plan, values));
  }
});

void test('required gate accepts only deliberate skips and successful selected jobs', () => {
  const jobs = {
    changes: { result: 'success' },
    build: { result: 'success' },
    checks: { result: 'success' },
    tests: { result: 'success' },
    browsers: { result: 'success' },
  };
  verifyJobs(plan, jobs);
  for (const name of ['changes', 'build', 'checks', 'tests', 'browsers'])
    for (const result of ['failure', 'cancelled', 'skipped'])
      assert.throws(() => verifyJobs(plan, { ...jobs, [name]: { result } }));
  const docs = { ...plan, releaseBuild: false, testFiles: [], matrix: { include: [] } };
  const fast = { changes: jobs.changes, checks: jobs.checks, tests: jobs.tests };
  verifyJobs(docs, fast);
  assert.throws(() => verifyJobs({ ...docs, releaseBuild: true }, fast), /Selected Release build/);
  assert.throws(
    () => verifyJobs({ ...docs, testFiles: plan.testFiles }, fast),
    /Selected browser jobs/,
  );
  verifyJobs(docs, { ...jobs, build: { result: 'skipped' }, browsers: { result: 'skipped' } });
  verifyJobs({ ...docs, releaseBuild: true }, { ...jobs, browsers: { result: 'skipped' } });
  assert.deepEqual(verifyBrowserResults(docs, []), { files: 0, tests: 0, batches: 0 });
  assert.throws(() => verifyJobs(docs, jobs), /Selected Release build/);
  assert.throws(
    () => verifyJobs(docs, { ...jobs, build: { result: 'skipped' } }),
    /Selected browser jobs/,
  );
});

void test('release proof rejects an abbreviated plan, a different head, or skipped work', () => {
  const release = {
    ...plan,
    releasePr: true,
    suite: 'full',
    full: true,
    backend: true,
    releaseBuild: true,
    smokeOnly: false,
    webChecks: ['portal'],
    webBuilds: ['portal'],
  };
  const jobs = Object.fromEntries(
    ['changes', 'build', 'checks', 'tests', 'browsers'].map((name) => [
      name,
      { result: 'success' },
    ]),
  );
  const options = { expectedHead: release.head, releaseBrowserFiles: release.testFiles };
  verifyJobs(release, jobs, options);
  assert.throws(() => verifyJobs({ ...release, head: 'different' }, jobs, options), /revision/);
  assert.throws(() => verifyJobs({ ...release, testFiles: [] }, jobs, options), /full backend/);
  assert.throws(
    () =>
      verifyJobs(release, jobs, {
        ...options,
        releaseBrowserFiles: [...release.testFiles, 'omitted.spec.ts'],
      }),
    /full browser inventory/,
  );
  assert.throws(
    () => verifyJobs(release, { ...jobs, browsers: { result: 'skipped' } }, options),
    /browser jobs/,
  );
});

void test('failed verification publishes fresh failure diagnostics and keeps the gate red', () => {
  const directory = mkdtempSync(resolve(tmpdir(), 'umbrine-coverage-failure-'));
  const planPath = resolve(directory, 'plan.json');
  const coveragePath = resolve(directory, 'coverage.json');
  const verify = (jobResults) =>
    spawnSync(
      process.execPath,
      [
        resolve(import.meta.dirname, 'verify.mjs'),
        '--plan',
        planPath,
        '--reports',
        resolve(directory, 'missing'),
      ],
      {
        encoding: 'utf8',
        env: {
          ...process.env,
          GITHUB_EVENT_NAME: 'push',
          CI_JOB_RESULTS: jobResults ? JSON.stringify(jobResults) : '',
        },
      },
    );
  const jobs = {
    changes: { result: 'success' },
    build: { result: 'success' },
    checks: { result: 'success' },
    tests: { result: 'success' },
    browsers: { result: 'failure' },
  };
  try {
    for (const scenario of ['failed job', 'stale report', 'missing reports', 'invalid plan']) {
      writeFileSync(planPath, scenario === 'invalid plan' ? '{' : JSON.stringify(plan));
      const failedJob = scenario === 'failed job' || scenario === 'stale report';
      if (scenario === 'failed job') rmSync(coveragePath, { force: true });
      else writeFileSync(coveragePath, JSON.stringify({ status: 'passed', plan: 'stale' }));
      const result = verify(failedJob ? jobs : undefined);
      assert.ifError(result.error);
      assert.equal(result.status, 1, scenario);
      const coverage = JSON.parse(readFileSync(coveragePath, 'utf8'));
      assert.equal(coverage.status, 'failed', scenario);
      assert(coverage.error.length > 0, scenario);
      assert.notEqual(coverage.plan, 'stale', scenario);
      if (failedJob) assert.match(coverage.error, /Selected browser jobs/);
    }
    writeFileSync(
      planPath,
      JSON.stringify({ ...plan, releaseBuild: false, testFiles: [], matrix: { include: [] } }),
    );
    const success = verify({
      ...jobs,
      build: { result: 'skipped' },
      browsers: { result: 'skipped' },
    });
    assert.ifError(success.error);
    assert.equal(success.status, 0);
    assert.deepEqual(JSON.parse(readFileSync(coveragePath, 'utf8')), {
      plan: plan.id,
      head: plan.head,
      status: 'passed',
      files: 0,
      tests: 0,
      batches: 0,
    });
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
});
