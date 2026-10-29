import assert from 'node:assert/strict';
import { access, mkdtemp, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { runEvaluation } from '../../eng/evals.mjs';

async function fixture(t, options = {}) {
  const repository = await mkdtemp(join(tmpdir(), 'umbrine-evals-launcher-'));
  t.after(() => rm(repository, { recursive: true, force: true }));
  const calls = [];
  const invoke = async (args) => {
    calls.push(args);
    if (args[0] === 'ps')
      return JSON.stringify(
        options.running
          ? [{ appHostPath: join(repository, 'orchestration/evals/Umbrine.Evals.AppHost.csproj') }]
          : [],
      );
    if (options.fail === args[0]) throw new Error('simulated CLI failure');
    if (args[0] === 'describe')
      return JSON.stringify({
        resources: [
          {
            displayName: 'inference-evals',
            state: options.state ?? 'Finished',
            exitCode: options.exitCode ?? 0,
          },
        ],
      });
    return '';
  };
  return { repository, invoke, calls, lock: join(repository, '.artifacts/evals-run.lock') };
}

await test('eval launcher propagates a failed gate and stops its own AppHost', async (t) => {
  const f = await fixture(t, { exitCode: 1 });
  assert.equal(await runEvaluation(['smoke'], f), 1);
  assert.deepEqual(
    f.calls.map((args) => args[0]),
    ['ps', 'start', 'resource', 'wait', 'describe', 'stop'],
  );
  await assert.rejects(access(f.lock));
});

await test('eval launcher refuses an existing AppHost without stopping it', async (t) => {
  const f = await fixture(t, { running: true });
  await assert.rejects(runEvaluation(['smoke'], f), /already running/);
  assert.deepEqual(
    f.calls.map((args) => args[0]),
    ['ps'],
  );
  await assert.rejects(access(f.lock));
});

await test('eval launcher cleans up partial startup failures', async (t) => {
  const f = await fixture(t, { fail: 'start' });
  await assert.rejects(runEvaluation(['smoke'], f), /CLI failure/);
  assert.equal(f.calls.at(-1)[0], 'stop');
  await assert.rejects(access(f.lock));
});

await test('eval launcher retains ownership when cleanup fails', async (t) => {
  const f = await fixture(t, { fail: 'stop' });
  await assert.rejects(runEvaluation(['smoke'], f), /CLI failure/);
  await access(f.lock);
});

await test('eval launcher cannot mistake an unstarted resource for a passing evaluation', async (t) => {
  const f = await fixture(t, { state: 'NotStarted' });
  await assert.rejects(runEvaluation(['smoke'], f), /did not finish/);
  assert.equal(f.calls.at(-1)[0], 'stop');
});

await test('offline profile cannot be switched to paid inference through overrides', async (t) => {
  const f = await fixture(t);
  await assert.rejects(runEvaluation(['offline', '--Evaluation:Live=true'], f), /profile/);
  assert.equal(f.calls.length, 0);
  assert.equal(await runEvaluation(['offline', '--Evaluation:Case=sparse-notes'], f), 0);
  assert.ok(f.calls[1].includes('--Evaluation:Live=false'));
});
