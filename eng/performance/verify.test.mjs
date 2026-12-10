import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdir, mkdtemp, writeFile, readFile, rm } from 'node:fs/promises';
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

function verify(directory) {
  const result = spawnSync(process.execPath, ['eng/performance/verify.mjs'], {
    encoding: 'utf8',
    timeout: 10_000,
    env: {
      ...process.env,
      UMBRINE_PERFORMANCE_RUN_ID: attemptId,
      UMBRINE_PERFORMANCE_REPORT_DIR: directory,
      UMBRINE_PERFORMANCE_PRIVATE_DIR: join(directory, 'unused-private-directory'),
    },
  });
  assert.ifError(result.error);
  assert.equal(result.status, 1, result.stderr);
  return result.stderr;
}

async function metadata(directory) {
  return JSON.parse(await readFile(join(directory, 'metadata.json'), 'utf8'));
}

void test('a repeated group cannot verify the previous attempt as the current attempt', async (t) => {
  const { prior } = await reportDirectory(t);
  assert.match(verify(prior), /metadata belongs to a different attempt/i);
  assert.equal((await metadata(prior)).status, 'passed');
});

void test('missing samples fail even when the previous attempt in the group sampled the API', async (t) => {
  const { prior, attempt } = await reportDirectory(t);
  await writeEvidence(attempt, attemptId, 'incomplete');
  await rm(join(attempt, 'api-process-summary.json'));
  assert.match(verify(attempt), /sample summary for the prepared API/i);
  assert.equal((await metadata(attempt)).status, 'failed');
  assert.equal((await metadata(prior)).status, 'passed');
});

void test('a missing export fails even when the previous attempt in the group exported it', async (t) => {
  const { prior, attempt } = await reportDirectory(t);
  await writeEvidence(attempt, attemptId, 'incomplete');
  assert.match(verify(attempt), /measured\.html/);
  assert.equal((await metadata(attempt)).status, 'failed');
  assert.equal((await metadata(prior)).status, 'passed');
});
