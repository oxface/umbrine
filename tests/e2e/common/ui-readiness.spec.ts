import { setTimeout } from 'node:timers/promises';
import { expect, test, type Page } from '../fixtures';
import { personnelOrigin } from '../environment';
import { register } from '../identity';
import { createOrganization } from '../organizations';
import { expectSaved, expectScreen } from '../readiness';

function gate() {
  let release = () => {};
  const promise = new Promise<void>((resolve) => {
    release = resolve;
  });
  return { promise, release };
}

async function personEditor(page: Page) {
  const stamp = Date.now();
  await page.goto('/');
  await register(page, `readiness-${stamp}`);
  const organization = await createOrganization(page, `Readiness ${stamp}`);
  const root = `/api/organizations/${organization}`;
  const session = await (await page.request.get('/api/session')).json();
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  expect(
    (
      await page.request.put(`${root}/business-grants/${session.user.id}`, {
        headers,
        data: { permission: 'personnel.people.manage', isGranted: true, expectedVersion: 0 },
      })
    ).ok(),
  ).toBe(true);
  const created = await page.request.post(`${root}/personnel/people`, {
    headers,
    data: { displayName: 'Readiness person', contactEmail: null },
  });
  expect(created.ok()).toBe(true);
  const person = await created.json();
  const url = `${personnelOrigin}/organizations/${organization}/people/${person.slug}`;
  await page.goto(url);
  await expectScreen(page, url, page.getByRole('textbox', { name: 'Display name', exact: true }));
  return { url, api: `${root}/personnel/people/${person.slug}` };
}

test('settled routes remain busy until initial reads finish, including slow responses', async ({
  page,
}) => {
  const { url, api } = await personEditor(page);
  const requested = gate();
  const release = gate();
  await page.route(`**${api}`, async (route) => {
    const response = await route.fetch();
    requested.release();
    await release.promise;
    await setTimeout(6000);
    await route.fulfill({ response });
  });
  try {
    await page.reload();
    await requested.promise;
    const main = page.getByRole('main');
    await expect(main).toHaveAttribute('data-route-state', 'settled');
    await expect(main).toHaveAttribute('data-pending-queries', /^[1-9]\d*$/);
    await expect(main).toHaveAttribute('aria-busy', 'true');
    const name = page.getByRole('textbox', { name: 'Display name', exact: true });
    await expect(name).toHaveCount(0);
    release.release();
    // Ordinary native assertions use the same operation budget as navigation/readiness.
    await expect(name).toBeVisible();
    await expectScreen(page, url, name);
  } finally {
    release.release();
  }
});

test('autosave preserves newer edits and acknowledges slow refreshes after the last save', async ({
  page,
}) => {
  const { api } = await personEditor(page);
  const started = [gate(), gate()];
  const release = [gate(), gate()];
  let writes = 0;
  let refreshes = 0;
  await page.route(`**${api}/draft`, async (route) => {
    const index = writes++;
    if (index < 2) {
      started[index].release();
      await release[index].promise;
    }
    await route.continue();
  });
  await page.route(`**${api}/history`, async (route) => {
    const response = await route.fetch();
    refreshes++;
    await setTimeout(6000);
    await route.fulfill({ response });
  });
  const name = page.getByRole('textbox', { name: 'Display name', exact: true });
  const saved = page.locator('[data-save-state]');
  try {
    await name.fill('First submitted edit');
    await started[0].promise;
    await name.fill('Newer edit during save');
    await expect(saved).toHaveAttribute('data-save-state', 'saving');
    release[0].release();
    await started[1].promise;
    await expect(name).toHaveValue('Newer edit during save');
    await expect(saved).toHaveAttribute('data-save-state', 'saving');
    release[1].release();
    await expectSaved(page);
    await expect(page.getByRole('status', { name: 'Activity', exact: true })).toHaveAttribute(
      'data-state',
      'saved',
    );
    await expect(name).toHaveValue('Newer edit during save');
    expect(writes).toBe(2);
    expect(refreshes).toBe(2);
    const persisted = await page.request.get(`${personnelOrigin}${api}`);
    expect(persisted.ok()).toBe(true);
    expect((await persisted.json()).draft.displayName).toBe('Newer edit during save');
  } finally {
    release.forEach((pending) => pending.release());
  }
});
