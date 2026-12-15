import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import test from 'node:test';
import { parse } from 'yaml';

const root = resolve(import.meta.dirname, '../../..');
const workflow = (name) => parse(readFileSync(resolve(root, '.github/workflows', name), 'utf8'));

void test('callers report their gate themselves and verify through the shared validation graph', () => {
  const validation = workflow('validation.yml');
  const jobs = validation.jobs;
  // The reusable workflow may not choose a cancellation group shared by both callers.
  assert.equal(validation.concurrency, undefined);
  assert.deepEqual(jobs.verify.needs, ['changes', 'build', 'checks', 'tests', 'browsers']);
  assert.equal(jobs.verify.if, 'always()');
  const verify = jobs.verify.steps.find(({ id }) => id === 'verify');
  assert.equal(verify.env.CI_JOB_RESULTS, '${{ toJSON(needs) }}');
  assert.match(verify.run, /^node eng\/repository\/ci\/verify\.mjs\n.*verified=true/s);
  assert.equal(
    validation.on.workflow_call.outputs.verified.value,
    '${{ jobs.verify.outputs.verified }}',
  );
  for (const job of Object.values(jobs))
    assert.doesNotMatch(String(job.name), /Repository integrity|Extended validation/);

  const gate = (job, needs = 'validation') => {
    assert.deepEqual(job.needs, needs);
    const [step] = job.steps;
    assert.equal(step.env.RESULT, '${{ needs.validation.result }}');
    assert.equal(step.env.VERIFIED, '${{ needs.validation.outputs.verified }}');
    assert.equal(step.run, 'test "$RESULT" = success && test "$VERIFIED" = true');
  };

  const ci = workflow('ci.yml');
  const draft = "github.event_name != 'pull_request' || !github.event.pull_request.draft";
  assert.equal(ci.jobs.validation.uses, './.github/workflows/validation.yml');
  assert.equal(ci.jobs.validation.if, draft);
  gate(ci.jobs.repository);
  assert.equal(ci.jobs.repository.if, `always() && (${draft})`);
  // A skipped draft gate reports a different name, so it cannot satisfy the required check.
  assert.equal(
    ci.jobs.repository.name,
    "${{ github.event_name == 'pull_request' && github.event.pull_request.draft && 'Repository integrity (deferred)' || 'Repository integrity' }}",
  );

  const extended = workflow('extended-validation.yml');
  assert.equal(extended.jobs.validation.uses, './.github/workflows/validation.yml');
  assert.equal(extended.jobs.validation.with.extended, true);
  gate(extended.jobs.extended, ['coverage', 'validation']);
  assert.equal(extended.jobs.extended.name, 'Extended validation');
  assert.notEqual(extended.concurrency.group, ci.concurrency.group);
  assert.doesNotMatch(extended.concurrency.group, /ci-required/);
});

function bash(t, script, env) {
  const dir = mkdtempSync(join(tmpdir(), 'umbrine-nightly-test-'));
  t.after(() => rmSync(dir, { recursive: true, force: true }));
  const output = join(dir, 'output');
  const summary = join(dir, 'summary');
  writeFileSync(output, '');
  writeFileSync(summary, '');
  const result = spawnSync('bash', ['-e', '-c', script], {
    env: {
      PATH: process.env.PATH,
      GITHUB_REPOSITORY: 'oxface/umbrine',
      GITHUB_SERVER_URL: 'https://github.com',
      GITHUB_OUTPUT: output,
      GITHUB_STEP_SUMMARY: summary,
      ...env,
    },
    encoding: 'utf8',
  });
  return {
    ...result,
    output: readFileSync(output, 'utf8'),
    summary: readFileSync(summary, 'utf8'),
  };
}

void test('a scheduled night validates main only when no nightly run verified its commit', (t) => {
  const extended = workflow('extended-validation.yml');
  const { coverage, validation, extended: check } = extended.jobs;
  // Only the schedule consults earlier runs; manual dispatch keeps validating every time.
  assert.equal(coverage.if, "github.event_name == 'schedule'");
  assert.equal(coverage['timeout-minutes'], 2);
  assert.deepEqual(coverage.permissions, { actions: 'read' });
  assert.equal(coverage.steps.length, 1);
  assert.equal(coverage.steps[0].uses, undefined);
  assert.equal(validation.needs, 'coverage');
  assert.equal(validation.if, "${{ !cancelled() && needs.coverage.outputs.validate != 'false' }}");
  assert.equal(
    validation.with.suite,
    "${{ github.event_name == 'schedule' && 'full' || inputs.e2e_suite }}",
  );
  // A skipped night leaves `Extended validation` skipped instead of reporting a pass.
  assert.equal(check.if, "always() && needs.coverage.outputs.validate != 'false'");

  const script = coverage.steps[0].run;
  const head = 'c'.repeat(40);
  // The stub answers each lookup with its already filtered `--jq` result.
  const gh = `gh() {
  [[ "$1" == api ]] || return 99
  case "$2" in
    "repos/oxface/umbrine/actions/workflows/extended-validation.yml/runs?event=schedule&status=success&head_sha=$HEAD_SHA&per_page=100")
      [[ "$RUNS" != fail ]] || return 97
      printf '%s\\n' "$RUNS" ;;
    repos/oxface/umbrine/actions/runs/*/jobs?per_page=100)
      local run="\${2#repos/oxface/umbrine/actions/runs/}"
      local conclusion="JOB_\${run%%/*}"
      [[ "\${!conclusion:-}" != fail ]] || return 96
      printf '%s\\n' "\${!conclusion:-}" ;;
    *) return 98 ;;
  esac
}
`;
  const run = (env) => bash(t, gh + script, { HEAD_SHA: head, RUNS: '', ...env });

  // The verified run is listed first (oldest first); later skipped nights have no passing check.
  const covered = run({ RUNS: '21\n22', JOB_21: 'success', JOB_22: 'skipped' });
  assert.equal(covered.status, 0, covered.stderr);
  assert.equal(covered.output, 'validate=false\n');
  assert.match(covered.summary, new RegExp(`actions/runs/21 already verified \`${head}\``));

  for (const env of [
    {},
    { RUNS: '23', JOB_23: 'skipped' },
    { RUNS: '24', JOB_24: 'failure' },
    { RUNS: '25\n26', JOB_25: 'fail', JOB_26: '' },
    { RUNS: 'fail' },
  ]) {
    const uncovered = run(env);
    assert.equal(uncovered.status, 0, uncovered.stderr);
    assert.equal(uncovered.output, 'validate=true\n');
    assert.match(uncovered.summary, /running the full validation/);
  }
});

void test('every uploaded artifact declares a short retention', () => {
  const uploads = [];
  for (const name of readdirSync(resolve(root, '.github/workflows'))) {
    if (!/\.ya?ml$/.test(name)) continue;
    for (const [id, job] of Object.entries(workflow(name).jobs))
      for (const step of job.steps ?? [])
        if (String(step.uses).startsWith('actions/upload-artifact@'))
          uploads.push([
            `${name}:${id}:${step.with?.name ?? step.with?.path}`,
            step.with?.['retention-days'],
          ]);
  }
  assert(uploads.length > 0);
  for (const [upload, days] of uploads)
    assert(Number.isInteger(days) && days >= 1 && days <= 7, `${upload} retention: ${days}`);
});
