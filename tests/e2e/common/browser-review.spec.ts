import { newAppContext, test, expect } from '../fixtures';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { readFile, rm } from 'node:fs/promises';
import { resolve, join } from 'node:path';
import { organizationOrigin, personnelOrigin, hiringOrigin, growthOrigin } from '../environment';

const execute = promisify(execFile);

test('prepared review sessions use real sign-in, repeatable fixtures and separate business access', async ({
  browser,
}) => {
  test.setTimeout(180_000);
  const directory = resolve('.artifacts/browser-review', `verification-${Date.now()}`);
  const env = {
    ...process.env,
    UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
    UMBRINE_REVIEW_FIXTURE_PORTAL: '',
    UMBRINE_REVIEW_ORGANIZATION_ORIGIN: organizationOrigin,
    UMBRINE_REVIEW_PERSONNEL_ORIGIN: personnelOrigin,
    UMBRINE_REVIEW_HIRING_ORIGIN: hiringOrigin,
    UMBRINE_REVIEW_GROWTH_ORIGIN: growthOrigin,
    UMBRINE_REVIEW_IDENTITY_ORIGIN: process.env.UMBRINE_E2E_IDENTITY_ORIGIN,
  };
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], { env });
    await execute('node', ['eng/browser-review/setup.mjs'], { env });
    const ready = JSON.parse(await readFile(join(directory, 'ready.json'), 'utf8')) as {
      organizationSlug: string;
      fixturePortal: string | null;
      sessions: Record<string, { path: string }>;
    };
    expect(ready.fixturePortal).toBeNull();
    const prefix = `/api/organizations/${ready.organizationSlug}`;
    for (const role of ['owner', 'maintainer', 'reader', 'outsider']) {
      const context = await newAppContext(browser, {
        storageState: ready.sessions[role]!.path,
        ignoreHTTPSErrors: true,
      });
      try {
        const people = await context.request.get(`${personnelOrigin}${prefix}/personnel/people`);
        expect(people.status()).toBe(role === 'outsider' ? 403 : 200);
        if (role !== 'outsider') {
          const rows = (await people.json()) as { displayName: string }[];
          expect(rows.filter((row) => row.displayName.startsWith('Review '))).toHaveLength(3);
        }
        const session = (await (
          await context.request.get(`${organizationOrigin}/api/session`)
        ).json()) as { csrfToken: string };
        const write = await context.request.post(`${personnelOrigin}${prefix}/personnel/people`, {
          data: { displayName: `Allowed ${role}`, contactEmail: null },
          headers: { 'X-CSRF-TOKEN': session.csrfToken },
        });
        expect(write.status()).toBe(['owner', 'maintainer'].includes(role) ? 200 : 403);
      } finally {
        await context.close();
      }
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
});
