import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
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

  const gate = (job) => {
    assert.equal(job.needs, 'validation');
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
  gate(extended.jobs.extended);
  assert.equal(extended.jobs.extended.name, 'Extended validation');
  assert.notEqual(extended.concurrency.group, ci.concurrency.group);
  assert.doesNotMatch(extended.concurrency.group, /ci-required/);
});
