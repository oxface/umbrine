import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { mkdir, mkdtemp, writeFile, readFile, rm, stat } from 'node:fs/promises';
import { createServer } from 'node:http';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';

const priorId = 'a'.repeat(32);
const attemptId = 'b'.repeat(32);

async function reportDirectory(t) {
  const outer = await mkdtemp(join(tmpdir(), 'umbrine-performance-evidence-'));
  t.after(() => rm(outer, { recursive: true, force: true }));
  const root = join(outer, 'performance', 'k6');
  const prior = join(root, priorId);
  const attempt = join(root, attemptId);
  await mkdir(prior, { recursive: true });
  await mkdir(attempt);
  await writeEvidence(prior, priorId, 'passed');
  await writeFile(join(prior, 'measured.html'), '<html>Previous export</html>');
  return { prior, attempt };
}

async function writeEvidence(directory, runId, status) {
  const writeJson = (name, value) => writeFile(join(directory, name), JSON.stringify(value));
  await writeJson('metadata.json', { schemaVersion: 1, runId, status, apiPid: 42 });
  await writeJson('api-process-summary.json', { pid: 42 });
  await writeFile(join(directory, 'api-process.jsonl'), '{"rssKiB":1234}\n');
  for (const phase of ['warmup', 'measured']) {
    await writeJson(`${phase}-outcome.json`, { code: 0 });
    await writeJson(`${phase}.json`, { metrics: {} });
  }
  await writeFile(join(directory, 'warmup.html'), '<html>Warmup export</html>');
}

// Run asynchronously so an in-process loopback server can answer the child's requests.
async function verify(directory, privateDirectory = join(directory, 'unused-private-directory')) {
  const child = spawn(process.execPath, ['eng/performance/verify.mjs'], {
    timeout: 30_000,
    env: {
      ...process.env,
      UMBRINE_PERFORMANCE_RUN_ID: attemptId,
      UMBRINE_PERFORMANCE_REPORT_DIR: directory,
      UMBRINE_PERFORMANCE_PRIVATE_DIR: privateDirectory,
    },
  });
  let output = '';
  child.stdout.on('data', (chunk) => (output += chunk));
  child.stderr.on('data', (chunk) => (output += chunk));
  const status = await new Promise((resolve, reject) => {
    child.on('error', reject);
    child.on('close', resolve);
  });

  assert.equal(status, 1, output);
  return output;
}

async function metadata(directory) {
  return JSON.parse(await readFile(join(directory, 'metadata.json'), 'utf8'));
}

void test('a repeated group cannot verify the previous attempt as the current attempt', async (t) => {
  const { prior } = await reportDirectory(t);
  assert.match(await verify(prior), /metadata belongs to a different attempt/i);
  assert.equal((await metadata(prior)).status, 'passed');
});

void test('missing samples fail even when the previous attempt in the group sampled the API', async (t) => {
  const { prior, attempt } = await reportDirectory(t);
  await writeEvidence(attempt, attemptId, 'incomplete');
  await rm(join(attempt, 'api-process-summary.json'));
  assert.match(await verify(attempt), /sample summary for the prepared API/i);
  assert.equal((await metadata(attempt)).status, 'failed');
  assert.equal((await metadata(prior)).status, 'passed');
});

void test('a missing export fails even when the previous attempt in the group exported it', async (t) => {
  const { prior, attempt } = await reportDirectory(t);
  await writeEvidence(attempt, attemptId, 'incomplete');
  assert.match(await verify(attempt), /measured\.html/);
  assert.equal((await metadata(attempt)).status, 'failed');
  assert.equal((await metadata(prior)).status, 'passed');
});

void test('a request that fails before a response keeps session credentials out of the console', async (t) => {
  const { attempt } = await reportDirectory(t);
  await writeEvidence(attempt, attemptId, 'incomplete');
  await writeFile(join(attempt, 'measured.html'), '<html>Measured export</html>');
  // Answer only the anonymous environment marker; drop every credential-bearing request.
  const server = createServer((request, response) => {
    if (request.url !== '/api/development/browser-environment') return request.socket.destroy();

    response.setHeader('Content-Type', 'application/json');
    response.end(JSON.stringify({ profile: 'e2e', inference: 'deterministic' }));
  });
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  t.after(() => new Promise((resolve) => server.close(resolve)));

  const cookie = 'cookie-value-that-must-stay-private';
  const csrfToken = 'csrf-value-that-must-stay-private';
  const saved = { session: { csrfToken }, cookie: `__Host-umbrine=${cookie}` };
  const privateDirectory = join(attempt, 'private');
  await mkdir(privateDirectory, { mode: 0o700 });
  await writeFile(
    join(privateDirectory, 'state.json'),
    JSON.stringify({
      base: `http://127.0.0.1:${server.address().port}`,
      config: { workflows: [] },
      workflows: {},
      actors: [saved],
      outsider: saved,
    }),
  );

  const output = await verify(attempt, privateDirectory);

  assert(!output.includes(cookie), output);
  assert(!output.includes(csrfToken), output);
  assert.match(output, /Fixture API GET \/api\/organizations failed before a response/);
  assert.equal((await metadata(attempt)).status, 'failed');
  const failure = join(privateDirectory, 'failure.json');
  assert.equal((await stat(failure)).mode & 0o777, 0o600);
  assert.match(await readFile(failure, 'utf8'), /persisted-state verification/);
});
