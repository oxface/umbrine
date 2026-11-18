import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import { chromium } from '@playwright/test';
import { origin, verifyEnvironment, signIn, privateJson, sessionDirectory } from './session.mjs';
import { seedWorkspace } from './fixtures.mjs';

const directory = await sessionDirectory(process.env.UMBRINE_REVIEW_OUTPUT_DIRECTORY);
await rm(join(directory, 'ready.json'), { force: true });
await rm(join(directory, 'failure.json'), { force: true });
const origins = Object.fromEntries(
  ['organization', 'personnel', 'hiring', 'growth'].map((name) => [
    name,
    origin(process.env[`UMBRINE_REVIEW_${name.toUpperCase()}_ORIGIN`]),
  ]),
);
const identityOrigin = origin(process.env.UMBRINE_REVIEW_IDENTITY_ORIGIN);
const fixturePortal = process.env.UMBRINE_REVIEW_FIXTURE_PORTAL;
if (fixturePortal && !Object.hasOwn(origins, fixturePortal))
  throw new Error('Unknown fixture authentication portal.');
// All customer API routes are hosted by the same BFF. Domain fixtures need its real OIDC
// session and APIs; the common browser-review journey retains the full portal sign-in contract.
const apiOrigins = fixturePortal
  ? Object.fromEntries(Object.keys(origins).map((name) => [name, origins[fixturePortal]]))
  : origins;
await verifyEnvironment(apiOrigins);
const browser = await chromium.launch();
let phase = 'sign-in';
try {
  const actors = {};
  const realm = JSON.parse(
    await readFile(
      new URL('../../orchestration/e2e/Keycloak/umbrine-realm.json', import.meta.url),
      'utf8',
    ),
  );
  for (const role of ['owner', 'maintainer', 'reader', 'outsider']) {
    phase = `${role} sign-in`;
    const user = realm.users.find((item) => item.username === `review-${role}`);
    actors[role] = await signIn(
      browser,
      origins,
      identityOrigin,
      user.username,
      user.credentials[0].value,
      fixturePortal,
    );
  }
  phase = 'workspace preparation';
  const organizationSlug = await seedWorkspace(
    actors,
    apiOrigins,
    process.env.UMBRINE_REVIEW_ORGANIZATION_NAME,
  );
  phase = 'private session storage';
  const sessions = {};
  for (const [role, actor] of Object.entries(actors)) {
    const path = join(directory, `${role}.json`);
    await privateJson(path, await actor.context.storageState());
    sessions[role] = { path, userId: actor.session.user.id };
  }
  await privateJson(join(directory, 'ready.json'), {
    profile: 'e2e',
    fixturePortal: fixturePortal || null,
    origins,
    identityOrigin,
    sessions,
    organizationSlug,
    createdAt: new Date().toISOString(),
  });
  console.log(
    `Browser review ready: E2E. Sessions: ${Object.keys(sessions).join(', ')}. Use pnpm browser:open.`,
  );
} catch (error) {
  await privateJson(join(directory, 'failure.json'), { phase, error: error.stack });
  // Browser failures can embed form values/URLs. Keep credentials out of Aspire console logs.
  console.error(
    error.message?.startsWith('Fixture API')
      ? error.message
      : `Browser setup failed during ${phase} (${error.name}). Check portal/realm origins and environment markers; no authenticated state was published.`,
  );
  process.exitCode = 1;
} finally {
  await browser.close();
}
