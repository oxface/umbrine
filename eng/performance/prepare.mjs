import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { mkdir, readFile, readdir } from 'node:fs/promises';
import { resolve } from 'node:path';
import { chromium } from '@playwright/test';
import {
  api,
  origin,
  privateJson,
  reportFailure,
  verifyEnvironment,
} from '../browser-review/session.mjs';
import { configuration } from './configuration.mjs';
import { credentials, describeServer, findServer, signIn } from './environment.mjs';
import { seedCriteria } from './workflows/criteria/fixture.mjs';
import { growthReviewPermissions, seedGrowthReviews } from './workflows/growth/fixture.mjs';
import { seedPersonnel } from './workflows/personnel/fixture.mjs';
import { writeRunMetadata } from './metadata.mjs';

const config = configuration({
  workflows: process.env.UMBRINE_PERFORMANCE_WORKFLOWS,
  profile: process.env.UMBRINE_PERFORMANCE_PROFILE,
  dataset: process.env.UMBRINE_PERFORMANCE_DATASET,
});
const base = origin(process.env.UMBRINE_PERFORMANCE_ORIGIN);
const identity = origin(process.env.UMBRINE_PERFORMANCE_IDENTITY);
const runId = process.env.UMBRINE_PERFORMANCE_RUN_ID;
assert.match(runId ?? '', /^[a-f0-9]{32}$/);
const directory = resolve(process.env.UMBRINE_PERFORMANCE_REPORT_DIR);
const privateDirectory = resolve(process.env.UMBRINE_PERFORMANCE_PRIVATE_DIR);
await mkdir(privateDirectory, { recursive: true, mode: 0o700 });
const initialMetadata = JSON.parse(await readFile(resolve(directory, 'metadata.json'), 'utf8'));
assert.equal(initialMetadata.runId, runId, 'Startup metadata belongs to a different attempt.');
assert.equal(initialMetadata.status, 'incomplete', 'Attempt is already finalized.');
const metadata = {
  ...initialMetadata,
  config,
  revision: execFileSync('git', ['rev-parse', 'HEAD'], { encoding: 'utf8' }).trim(),
  workingTreeDirty:
    execFileSync('git', ['status', '--porcelain'], { encoding: 'utf8' }).trim().length > 0,
  harnessSha256: await harnessHash(),
  nodeVersion: process.version,
  k6Version: process.env.UMBRINE_PERFORMANCE_K6_VERSION,
  execution: 'Aspire-managed native k6 container',
  k6ContainerLimits: { cpus: 2, memoryMiB: 512, swapMiB: 0, tasks: 128 },
  build: 'Release',
  environment: 'Development',
  status: 'incomplete',
  stage: 'admission',
  dataset: {},
};
await writeRunMetadata(directory, metadata);
// Seed the complete-directory fixture after every other workflow that creates people.
const registry = {
  'hiring-criteria': seedCriteria,
  'growth-reviews': seedGrowthReviews,
  'personnel-profiles': seedPersonnel,
};
let browser;
try {
  await verifyEnvironment({ server: base });
  const pid = await findServer(runId);
  metadata.apiPid = pid;
  metadata.runtime = await describeServer(pid);
  metadata.stage = 'authentication';
  browser = await chromium.launch();
  const actors = [];
  for (const name of ['review-owner', 'review-maintainer', 'review-reader'])
    actors.push(await signIn(browser, base, identity, name));
  const outsider = await signIn(browser, base, identity, 'review-outsider');
  assert.equal(new Set(actors.map((actor) => actor.session.user.id)).size, config.authors);
  metadata.stage = 'seeding';
  const owner = actors[0];
  const organization = await api(owner, base, '/api/organizations', 'POST', {
    name: 'Performance workspace',
  });
  const prefix = `/api/organizations/${organization.slug}`;
  for (const actor of actors.slice(1)) {
    const invitation = await api(owner, base, `${prefix}/invitations`, 'POST', {
      email: `${actor.username}@example.test`,
    });
    await api(
      actor,
      base,
      `/api/invitations/${encodeURIComponent(invitation.token)}/accept`,
      'POST',
    );
  }
  const workflowPermissions = {
    'hiring-criteria': ['hiring.criteria.view', 'hiring.criteria.maintain'],
    'personnel-profiles': ['personnel.people.view', 'personnel.people.manage'],
    'growth-reviews': growthReviewPermissions,
  };
  const permissions = [...new Set(config.workflows.flatMap((id) => workflowPermissions[id]))];
  const role = await api(owner, base, `${prefix}/business-roles`, 'POST', {
    name: 'Performance author',
    permissions,
  });
  for (const actor of actors)
    await api(
      owner,
      base,
      `${prefix}/business-roles/${role.slug}/members/${actor.session.user.id}`,
      'PUT',
      { isAssigned: true, expectedVersion: 0 },
    );
  const foreign = await api(outsider, base, '/api/organizations', 'POST', {
    name: 'Isolation control',
  });
  const context = { base, prefix, actors, config };
  const workflows = {};
  for (const [id, seed] of Object.entries(registry)) {
    if (!config.workflows.includes(id)) continue;

    console.log(`Seeding ${id} (${config.dataset}) through business HTTP APIs.`);
    workflows[id] = await seed(context);
    metadata.dataset[id] = workflows[id].dataset;
  }
  await assertIsolation();
  const auth = await Promise.all(actors.map((actor) => credentials(actor, base)));
  const outsiderAuth = await credentials(outsider, base);
  const fixtureFile = resolve(privateDirectory, 'fixture.json');
  await privateJson(fixtureFile, {
    origin: base,
    host: new URL(base).host,
    config,
    actors: auth,
    workflows,
  });

  await privateJson(resolve(privateDirectory, 'state.json'), {
    base,
    config,
    workflows,
    foreignOrganizationId: foreign.id,
    actors: actors.map((actor, index) => ({ session: actor.session, ...auth[index] })),
    outsider: { session: outsider.session, ...outsiderAuth },
  });
  metadata.stage = 'prepared';
  metadata.preparedAt = new Date().toISOString();
  console.log(`Prepared ${JSON.stringify(metadata.dataset)} for native k6.`);

  async function assertIsolation() {
    for (const fixture of Object.values(workflows)) {
      const denied = await outsider.context.request.get(`${base}${fixture.path}`);
      assert([403, 404].includes(denied.status()), 'Another tenant cannot read the workspace.');
    }
    const organizations = await api(owner, base, '/api/organizations');
    assert(!organizations.some((item) => item.id === foreign.id));
  }
} catch (error) {
  metadata.status = 'failed';
  await reportFailure(
    resolve(privateDirectory, 'failure.json'),
    metadata.stage,
    error,
    `Performance preparation failed during ${metadata.stage} (${error.name}). Details are in the private failure record.`,
  );
} finally {
  const cleanup = await Promise.allSettled([browser?.close()]);
  if (cleanup.some((result) => result.status === 'rejected')) {
    metadata.status = 'failed';
    metadata.stage = 'browser cleanup';
    process.exitCode = 1;
  }
  await writeRunMetadata(directory, metadata);
}

async function harnessHash() {
  const hash = createHash('sha256');
  async function add(directory) {
    for (const entry of (await readdir(directory, { withFileTypes: true })).sort((a, b) =>
      a.name.localeCompare(b.name),
    )) {
      const path = resolve(directory, entry.name);
      if (entry.isDirectory()) await add(path);
      else {
        hash.update(path.slice(resolve('eng/performance').length));
        hash.update(await readFile(path));
      }
    }
  }
  await add(resolve('eng/performance'));
  return hash.digest('hex');
}
