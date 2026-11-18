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
  testFiles: ['tests/e2e/a.spec.ts', 'tests/e2e/b.spec.ts'],
  matrix: {
    include: [
      { id: '1', shard: '1/2' },
      { id: '2', shard: '2/2' },
    ],
  },
};
const report = (file, current) => ({
  config: {
    workers: 1,
    forbidOnly: true,
    projects: [{ retries: 0, repeatEach: 1 }],
    shard: { current, total: 2 },
    metadata: { environment: { revision: plan.head, selection: { ciPlan: plan.id } } },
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

void test('all planned shards reconcile complete passing cases', () => {
  assert.deepEqual(verifyBrowserResults(plan, reports()), { files: 2, tests: 2, batches: 2 });
});

void test('missing, duplicate, unrelated and stale batch reports cannot produce green coverage', () => {
  assert.throws(() => verifyBrowserResults(plan, [report('a.spec.ts', 1)]), /Every planned/);
  assert.throws(
    () => verifyBrowserResults(plan, [report('a.spec.ts', 1), report('b.spec.ts', 1)]),
    /Duplicate browser shard/,
  );
  assert.throws(
    () => verifyBrowserResults(plan, [report('a.spec.ts', 1), report('other.spec.ts', 2)]),
    /Unplanned browser/,
  );
  assert.throws(
    () => verifyBrowserResults(plan, [report('a.spec.ts', 1), report('a.spec.ts', 2)]),
    /Duplicate browser test/,
  );
  for (const field of ['ciPlan', 'revision']) {
    const values = reports();
    if (field === 'ciPlan') values[1].config.metadata.environment.selection.ciPlan = 'old';
    else values[1].config.metadata.environment.revision = 'old';
    assert.throws(() => verifyBrowserResults(plan, values), /another/);
  }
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
    browsers: { result: 'success' },
  };
  verifyJobs(plan, jobs);
  for (const name of ['changes', 'build', 'checks', 'browsers'])
    for (const result of ['failure', 'cancelled', 'skipped'])
      assert.throws(() => verifyJobs(plan, { ...jobs, [name]: { result } }));
  const docs = { ...plan, testFiles: [], matrix: { include: [] } };
  verifyJobs(docs, { ...jobs, build: { result: 'skipped' }, browsers: { result: 'skipped' } });
  verifyJobs({ ...docs, backend: true }, { ...jobs, browsers: { result: 'skipped' } });
  assert.deepEqual(verifyBrowserResults(docs, []), { files: 0, tests: 0, batches: 0 });
  assert.throws(() => verifyJobs(docs, jobs), /Selected Release build/);
  assert.throws(
    () => verifyJobs(docs, { ...jobs, build: { result: 'skipped' } }),
    /Selected browser jobs/,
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
        env: { ...process.env, CI_JOB_RESULTS: jobResults ? JSON.stringify(jobResults) : '' },
      },
    );
  const jobs = {
    changes: { result: 'success' },
    build: { result: 'success' },
    checks: { result: 'success' },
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
    writeFileSync(planPath, JSON.stringify({ ...plan, testFiles: [], matrix: { include: [] } }));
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
