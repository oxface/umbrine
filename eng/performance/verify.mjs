import assert from 'node:assert/strict';
import { readFile, stat } from 'node:fs/promises';
import { resolve } from 'node:path';
import { request } from '@playwright/test';
import { api, privateJson, reportFailure, verifyEnvironment } from '../browser-review/session.mjs';
import { verifyCriteria } from './workflows/criteria/fixture.mjs';
import { verifyGrowthReviews } from './workflows/growth/fixture.mjs';
import { verifyPersonnel } from './workflows/personnel/fixture.mjs';
import { writeRunMetadata } from './metadata.mjs';

const runId = process.env.UMBRINE_PERFORMANCE_RUN_ID;
assert.match(runId ?? '', /^[a-f0-9]{32}$/);
const directory = resolve(process.env.UMBRINE_PERFORMANCE_REPORT_DIR);
const privateDirectory = resolve(process.env.UMBRINE_PERFORMANCE_PRIVATE_DIR);
const metadata = await readJson('metadata.json');
assert(metadata, 'Missing preparation metadata.');
assert.equal(metadata.runId, runId, 'Preparation metadata belongs to a different attempt.');
assert.equal(metadata.status, 'incomplete', 'Attempt is already finalized.');
const clients = [];
try {
  metadata.stage = 'native load verification';
  metadata.api = await readJson('api-process-summary.json');
  assert(
    Number.isInteger(metadata.apiPid) && metadata.api?.pid === metadata.apiPid,
    'Missing sample summary for the prepared API process.',
  );
  await requireNonEmpty('api-process.jsonl');
  const summaries = {};
  for (const phase of ['warmup', 'measured']) {
    const outcome = await readJson(`${phase}-outcome.json`);
    assert.equal(outcome?.code, 0, `Native k6 ${phase} must exit successfully.`);
    summaries[phase] = await readJson(`${phase}.json`);
    assert(summaries[phase], `Missing ${phase} summary.`);
    await requireNonEmpty(`${phase}.html`);
    for (const metric of Object.values(summaries[phase].metrics))
      for (const threshold of Object.values(metric.thresholds ?? {}))
        assert.equal(threshold.ok, true);
  }
  const state = await readJson(resolve(privateDirectory, 'state.json'));
  assert(state, 'Missing prepared fixture.');
  await verifyEnvironment({ server: state.base });
  const actors = [];
  for (const saved of state.actors) actors.push(await actor(saved));
  const outsider = await actor(state.outsider);
  const registry = {
    'hiring-criteria': { verify: verifyCriteria, counter: 'committed_criteria_saves' },
    'personnel-profiles': { verify: verifyPersonnel, counter: 'committed_people_saves' },
    'growth-reviews': { verify: verifyGrowthReviews, counter: 'committed_review_assessment_saves' },
  };
  metadata.stage = 'persisted-state verification';
  metadata.verification = {};
  for (const id of state.config.workflows) {
    const operation = registry[id];
    const saves =
      (summaries.warmup.metrics[operation.counter]?.values.count ?? 0) +
      (summaries.measured.metrics[operation.counter]?.values.count ?? 0);
    metadata.verification[id] = await operation.verify({
      base: state.base,
      actors,
      config: state.config,
      fixture: state.workflows[id],
      saves,
    });
    const denied = await outsider.context.request.get(`${state.base}${state.workflows[id].path}`);
    assert([403, 404].includes(denied.status()), 'Another tenant cannot read the workspace.');
  }
  const organizations = await api(actors[0], state.base, '/api/organizations');
  assert(!organizations.some((item) => item.id === state.foreignOrganizationId));
  metadata.verification.tenantIsolation = true;
  await privateJson(resolve(directory, 'verification.json'), metadata.verification);
  metadata.stage = 'verified';
  console.log(`Native k6 ${state.config.profile} verified: ${resolve(directory, 'measured.html')}`);
} catch (error) {
  metadata.status = 'failed';
  await reportFailure(
    resolve(privateDirectory, 'failure.json'),
    metadata.stage,
    error,
    `Performance verification failed during ${metadata.stage} (${error.name}). Details are in the private failure record.`,
  );
} finally {
  const cleanup = await Promise.allSettled(clients.map((client) => client.dispose()));
  if (cleanup.some((result) => result.status === 'rejected')) {
    metadata.status = 'failed';
    metadata.stage = 'cleanup';
    process.exitCode = 1;
  }
  metadata.completedAt = new Date().toISOString();
  await writeRunMetadata(directory, metadata);
}

async function actor(saved) {
  const client = await request.newContext({
    extraHTTPHeaders: { Cookie: saved.cookie },
  });
  clients.push(client);
  return { session: saved.session, context: { request: client } };
}
async function requireNonEmpty(name) {
  const file = await stat(resolve(directory, name)).catch((error) => {
    if (error.code !== 'ENOENT') throw error;
    return null;
  });
  assert(file?.isFile() && file.size > 0, `Missing or empty ${name}.`);
}

async function readJson(name) {
  try {
    return JSON.parse(await readFile(resolve(directory, name), 'utf8'));
  } catch (error) {
    if (error.code !== 'ENOENT') throw error;
    return null;
  }
}
