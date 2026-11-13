import { parseArgs } from 'node:util';
import { readFile } from 'node:fs/promises';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';
import { request } from '@playwright/test';
import { sessionDirectory, verifyEnvironment } from './session.mjs';

const { values } = parseArgs({
  options: {
    as: { type: 'string', default: 'owner' },
    portal: { type: 'string', default: 'organization' },
    mobile: { type: 'boolean', default: false },
    headed: { type: 'boolean', default: false },
  },
});
const role = values.as;
const directory = await sessionDirectory();
let ready;
try {
  ready = JSON.parse(await readFile(join(directory, 'ready.json'), 'utf8'));
} catch {
  throw new Error(
    'No prepared browser session. Start the matching AppHost browser-review resource first.',
  );
}
if (
  ready.profile !== 'e2e' ||
  !Object.hasOwn(ready.sessions, role) ||
  !Object.hasOwn(ready.origins, values.portal)
)
  throw new Error(
    'Select a prepared E2E account and organization, personnel, hiring or growth portal.',
  );
await verifyEnvironment(ready.origins);
const session = ready.sessions[role];
const client = await request.newContext({ storageState: session.path, ignoreHTTPSErrors: true });
try {
  const response = await client.get(`${ready.origins.organization}/api/session`, {
    maxRedirects: 0,
  });
  if (!response.ok() || (await response.json()).user.id !== session.userId)
    throw new Error(
      'Browser session expired or changed. Start browser-review again to log in; no data has been reset.',
    );
} finally {
  await client.dispose();
}

const name = `umbrine-e2e-${role}`;
const run = (...args) => {
  const result = spawnSync('pnpm', ['exec', 'playwright', 'cli', `-s=${name}`, ...args], {
    stdio: 'inherit',
  });
  if (result.error || result.status !== 0) throw new Error('Playwright CLI command failed.');
};
run(
  'open',
  'about:blank',
  '--browser=chromium',
  '--config=eng/browser-review/playwright.config.json',
  ...(values.mobile ? ['--mobile'] : []),
  ...(values.headed ? ['--headed'] : []),
);
run('state-load', session.path);
let path = '';
if (ready.organizationSlug && role !== 'outsider') {
  path = `/organizations/${ready.organizationSlug}`;
  if (values.portal === 'personnel') path += '/people';
  if (values.portal === 'hiring') path += '/criteria';
  if (values.portal === 'growth') path += '/roadmap';
}
run('goto', ready.origins[values.portal] + path);
console.log(`Interactive E2E browser: pnpm exec playwright cli -s=${name} snapshot`);
