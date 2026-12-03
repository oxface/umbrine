import assert from 'node:assert/strict';
import { mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';
import { isReleaseProposal } from './release-candidate.mjs';
import { readBrowserFiles } from './selection.mjs';

export function verifyJobs(plan, jobs, { expectedHead, releaseBrowserFiles } = {}) {
  if (expectedHead)
    assert.equal(plan.head, expectedHead, 'CI plan belongs to a different revision');
  if (releaseBrowserFiles) {
    assert(
      plan.releaseCandidate === true &&
        plan.suite === 'full' &&
        plan.full === true &&
        plan.backend === true &&
        plan.releaseBuild === true &&
        plan.smokeOnly === false &&
        plan.webChecks.length > 0 &&
        plan.webBuilds.length > 0 &&
        plan.testFiles.length > 0,
      'Release candidate requires a full backend, frontend and browser plan',
    );
    assert.deepEqual(
      [...plan.testFiles].sort((left, right) => left.localeCompare(right)),
      [...releaseBrowserFiles].sort((left, right) => left.localeCompare(right)),
      'Release plan must cover the full browser inventory',
    );
  }

  assert.equal(jobs.changes?.result, 'success', 'changes must succeed');
  assert.equal(
    jobs.build?.result ?? 'skipped',
    plan.releaseBuild ? 'success' : 'skipped',
    'Selected Release build must succeed',
  );
  assert.equal(jobs.checks?.result, 'success', 'checks must succeed');
  assert.equal(
    jobs.browsers?.result ?? 'skipped',
    plan.testFiles.length ? 'success' : 'skipped',
    'Selected browser jobs must succeed',
  );
}

export function verifyBrowserResults(plan, reports) {
  assert.equal(
    reports.length,
    plan.matrix.include.length,
    'Every planned browser batch must report',
  );
  const files = new Set();
  const tests = new Set();
  const batches = new Set();
  const owners = new Map();
  const ids = new Set();
  const expectedSmokeCases = new Set();
  for (const batch of plan.matrix.include) {
    assert(!ids.has(batch.id), 'Duplicate planned browser batch');
    ids.add(batch.id);
    assert(typeof batch.testList === 'string', 'Missing planned browser test list');
    if (plan.smokeOnly) {
      assert(batch.smokeCases?.length > 0, 'Missing planned smoke cases');
      for (const { id } of batch.smokeCases) expectedSmokeCases.add(id);
    }
    for (const file of batch.testFiles) {
      assert(
        !owners.has(file) || owners.get(file) === batch.group,
        'Browser file belongs to multiple groups',
      );
      owners.set(file, batch.group);
    }
  }
  assert.deepEqual(
    [...owners.keys()].sort((left, right) => left.localeCompare(right)),
    [...plan.testFiles].sort((left, right) => left.localeCompare(right)),
    'Browser groups must cover the complete selection',
  );
  for (const report of reports) {
    assert.equal(
      report.config.metadata.environment.selection.ciPlan,
      plan.id,
      'Report belongs to another CI plan',
    );
    assert.equal(
      report.config.metadata.environment.revision,
      plan.head,
      'Report belongs to another revision',
    );
    assert.equal(report.config.workers, 1, 'Browser batches must use one worker');
    assert.equal(report.config.forbidOnly, true, 'Exclusive tests must be rejected');
    for (const project of report.config.projects) {
      assert.equal(project.retries, 0, 'Browser batches must not retry tests');
      assert.equal(project.repeatEach, 1, 'Browser batches must not repeat tests');
    }
    assert.equal(report.errors?.length ?? 0, 0, 'Browser suite did not complete');
    const arguments_ = report.config.metadata.environment.selection.arguments ?? [];
    assert(
      !arguments_.some((value) => /^--grep(?:-invert)?(?:=|$)/.test(value)),
      'Browser batches must not filter cases within selected files',
    );
    const lists = arguments_.flatMap((value, index) =>
      value === '--test-list' ? [arguments_[index + 1]] : [],
    );
    assert.equal(lists.length, 1, 'Browser batch must use its planned test list');
    const { current, total } = report.config.shard ?? {};
    const batch = plan.matrix.include.find(
      (value) =>
        value.testList === lists[0]?.replaceAll('\\', '/') && value.shard === `${current}/${total}`,
    );
    assert(batch, 'Unexpected browser batch or shard');
    assert(!batches.has(batch.id), 'Duplicate browser batch');
    batches.add(batch.id);

    const visit = (suites) => {
      for (const suite of suites) {
        for (const spec of suite.specs ?? []) {
          const file = `tests/e2e/${spec.file
            .replaceAll('\\', '/')
            .split('/tests/e2e/')
            .at(-1)
            .replace(/^tests\/e2e\//, '')}`;
          assert(batch.testFiles.includes(file), `Unplanned browser file in ${batch.id}: ${file}`);
          assert(spec.tests.length > 0, `No cases in ${file}`);
          files.add(file);
          for (const test of spec.tests) {
            const key = `${spec.id}:${test.projectName}`;
            if (plan.smokeOnly)
              assert(
                batch.smokeCases.some(({ id }) => id === key),
                `Unplanned smoke case in ${batch.id}: ${file}: ${spec.title}`,
              );
            assert(!tests.has(key), `Duplicate browser test: ${file}: ${spec.title}`);
            tests.add(key);
            assert.equal(
              test.status,
              'expected',
              `Browser test incomplete or failed: ${file}: ${spec.title}`,
            );
            assert.equal(
              test.expectedStatus,
              'passed',
              'Expected failures are not passing coverage',
            );
            assert.deepEqual(
              test.results.map((result) => result.status),
              ['passed'],
              'Every test must pass once without retries',
            );
          }
        }
        visit(suite.suites ?? []);
      }
    };
    visit(report.suites);
  }
  assert.deepEqual(
    [...files].sort((left, right) => left.localeCompare(right)),
    [...plan.testFiles].sort((left, right) => left.localeCompare(right)),
    'Selected browser files are missing',
  );
  if (plan.smokeOnly)
    assert.deepEqual(tests, expectedSmokeCases, 'Selected smoke cases are missing');
  return { files: files.size, tests: tests.size, batches: reports.length };
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const { values } = parseArgs({
    options: {
      plan: { type: 'string', default: '.artifacts/ci/plan.json' },
      reports: { type: 'string', default: '.artifacts/ci/browser-results' },
    },
  });
  let plan;
  let result;
  try {
    plan = JSON.parse(readFileSync(values.plan, 'utf8'));
    const {
      CI_JOB_RESULTS,
      CI_REQUIRE_RELEASE,
      CI_EXPECTED_HEAD,
      GITHUB_EVENT_NAME,
      GITHUB_EVENT_PATH,
      GITHUB_REPOSITORY,
    } = process.env;
    if (CI_JOB_RESULTS || CI_EXPECTED_HEAD) {
      const pull =
        GITHUB_EVENT_NAME === 'pull_request' && GITHUB_EVENT_PATH
          ? JSON.parse(readFileSync(GITHUB_EVENT_PATH, 'utf8')).pull_request
          : undefined;
      const requireRelease =
        CI_REQUIRE_RELEASE === 'true' ||
        isReleaseProposal(GITHUB_EVENT_NAME, GITHUB_REPOSITORY, pull);
      verifyJobs(plan, JSON.parse(CI_JOB_RESULTS), {
        expectedHead: CI_EXPECTED_HEAD,
        releaseBrowserFiles: requireRelease
          ? readBrowserFiles(resolve(import.meta.dirname, '../..'))
          : undefined,
      });
    }
    const reports = plan.testFiles.length
      ? readdirSync(values.reports, { withFileTypes: true })
          .filter((entry) => entry.isDirectory())
          .map((entry) =>
            JSON.parse(readFileSync(resolve(values.reports, entry.name, 'results.json'), 'utf8')),
          )
      : [];
    result = { status: 'passed', ...verifyBrowserResults(plan, reports) };
  } catch (error) {
    result = { status: 'failed', error: error.message };
    process.exitCode = 1;
    console.error(error.message);
  }

  const summary =
    JSON.stringify({ plan: plan?.id ?? null, head: plan?.head ?? null, ...result }, null, 2) + '\n';
  mkdirSync(dirname(values.plan), { recursive: true });
  writeFileSync(resolve(dirname(values.plan), 'coverage.json'), summary);
  console.log(summary);
}
