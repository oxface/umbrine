import assert from 'node:assert/strict';
import { mkdtemp, readFile, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { runBrowserBatch } from './supervisor.mjs';

const pilotTest = process.platform === 'win32' ? test.skip : test;
const child = (source) => ({
  command: process.execPath,
  args: ['--input-type=module', '-e', source],
});
const host = child(`
  import { existsSync, renameSync, writeFileSync } from 'node:fs';
  import { dirname, join } from 'node:path';
  const file = process.env.UmbrineBrowserRunner__EndpointFile;
  const names = ['IDENTITY', 'ORGANIZATION', 'PERSONNEL', 'MAIL', 'HIRING', 'OPERATOR', 'GROWTH', 'HELP'];
  writeFileSync(file + '.tmp', JSON.stringify(Object.fromEntries(
    names.map((name) => ['UMBRINE_E2E_' + name + '_ORIGIN', 'https://localhost:20001'])
  )));
  renameSync(file + '.tmp', file);
  setInterval(() => { if (existsSync(join(dirname(file), 'stop'))) process.exit(0); }, 10);
`);

async function fixture(t) {
  const directory = await mkdtemp(join(tmpdir(), 'umbrine-browser-supervisor-'));
  t.after(() => rm(directory, { recursive: true, force: true }));
  return {
    cwd: directory,
    artifacts: directory,
    startupMs: 3000,
    browserMs: 3000,
    shutdownMs: 3000,
    signal: new AbortController().signal,
    runtime: host,
    phases: async () =>
      (await readFile(join(directory, 'phases.jsonl'), 'utf8'))
        .trim()
        .split('\n')
        .map((line) => JSON.parse(line).phase),
  };
}

void pilotTest(
  'supervisor passes ready endpoints to Playwright and waits for graceful runtime teardown',
  async (t) => {
    const config = await fixture(t);
    await runBrowserBatch({
      ...config,
      browser: child(
        "if (process.env.UMBRINE_E2E_OPERATOR_ORIGIN !== 'https://localhost:20001') process.exit(2)",
      ),
    });
    assert.deepEqual(await config.phases(), ['startup', 'playwright', 'cleanup', 'passed']);
  },
);

void pilotTest('supervisor bounds a wedged browser and retains the failure phase', async (t) => {
  const config = await fixture(t);
  await assert.rejects(
    runBrowserBatch({
      ...config,
      browser: child('setInterval(() => {}, 1000)'),
      browserMs: 200,
    }),
    /playwright exceeded/,
  );
  assert.deepEqual(await config.phases(), ['startup', 'playwright', 'failed', 'cleanup']);
});

void pilotTest(
  'supervisor bounds both unavailable readiness and a stuck runtime cleanup',
  async (t) => {
    const config = await fixture(t);
    await assert.rejects(
      runBrowserBatch({
        ...config,
        runtime: child('setInterval(() => {}, 1000)'),
        browser: child('process.exit(99)'),
        startupMs: 200,
        shutdownMs: 200,
      }),
      /startup exceeded/,
    );
    assert.deepEqual(await config.phases(), ['startup', 'failed', 'cleanup', 'failed']);
  },
);

void pilotTest('supervisor fails if the runtime dies after publishing readiness', async (t) => {
  const config = await fixture(t);
  const runtime = child(host.args[2] + '\nsetTimeout(() => process.exit(7), 500);');
  await assert.rejects(
    runBrowserBatch({ ...config, runtime, browser: child('setInterval(() => {}, 1000)') }),
    /Disposable runtime exited early: exit 7/,
  );
  assert.deepEqual(await config.phases(), ['startup', 'playwright', 'failed', 'cleanup']);
});

void pilotTest('supervisor fails when runtime teardown returns a nonzero exit', async (t) => {
  const config = await fixture(t);
  const runtime = child(host.args[2].replace('process.exit(0)', 'process.exit(8)'));
  await assert.rejects(
    runBrowserBatch({ ...config, runtime, browser: child('process.exit(0)') }),
    /Runtime cleanup ended with exit 8/,
  );
  assert.deepEqual(await config.phases(), ['startup', 'playwright', 'cleanup', 'failed']);
});
