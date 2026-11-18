import assert from 'node:assert/strict';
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
    checks: { result: 'success' },
    browsers: { result: 'success' },
  };
  verifyJobs(plan, jobs);
  for (const name of ['changes', 'checks', 'browsers'])
    for (const result of ['failure', 'cancelled', 'skipped'])
      assert.throws(() => verifyJobs(plan, { ...jobs, [name]: { result } }));
  const docs = { ...plan, testFiles: [], matrix: { include: [] } };
  verifyJobs(docs, { ...jobs, browsers: { result: 'skipped' } });
  assert.deepEqual(verifyBrowserResults(docs, []), { files: 0, tests: 0, batches: 0 });
  assert.throws(() => verifyJobs(docs, jobs), /Selected browser jobs/);
});
