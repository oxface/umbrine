import { readFile } from 'node:fs/promises';
import type { components } from '../../../packages/api-client/src/generated/api';
import { personnelOrigin } from '../environment';
import { expect, test, type APIResponse } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { deferred, expectScreen } from '../readiness';

type Schema = components['schemas'];

test.use({ video: process.env.UMBRINE_E2E_RECORD_VIDEO === '1' ? 'on' : 'off' });

async function read<T>(response: APIResponse): Promise<T> {
  await expect(response).toBeOK();
  return response.json() as Promise<T>;
}

test('Export all people downloads every recorded profile and ignores the active filter', async ({
  page,
}, testInfo) => {
  test.slow();
  await page.setViewportSize({ width: 1440, height: 900 });
  await page.goto('/');
  await register(page, `people-export-${Date.now().toString(36)}`);
  const slug = await createOrganization(page, 'People Export Studio');
  const base = `/api/organizations/${slug}`;
  const people = `${base}/personnel/people`;
  const session = await read<Schema['SessionResponse']>(await page.request.get('/api/session'));
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const grant = (permission: string, isGranted: boolean, expectedVersion: number) =>
    page.request.put(`${base}/business-grants/${session.user.id}`, {
      headers,
      data: { permission, isGranted, expectedVersion },
    });
  await expect(await grant('personnel.people.manage', true, 0)).toBeOK();

  const create = async (displayName: string, contactEmail: string | null) =>
    read<Schema['PersonDetail']>(
      await page.request.post(people, { headers, data: { displayName, contactEmail } }),
    );
  const record = async (displayName: string, contactEmail: string | null) => {
    const draft = await create(displayName, contactEmail);
    return read<Schema['PersonDetail']>(
      await page.request.post(`${people}/${draft.slug}/apply`, {
        headers,
        data: { expectedVersion: draft.version },
      }),
    );
  };

  const csv = 'person_source_key_v1,display_name,contact_email\r\nhr-1,"Chen, Riley",\r\n';
  const preview = await read<Schema['BaselineImportPreview']>(
    await page.request.post(`${people}/baseline-import/preview`, { headers, data: { csv } }),
  );
  await expect(
    await page.request.post(`${people}/baseline-import/apply`, {
      headers,
      data: { csv, revision: preview.revision },
    }),
  ).toBeOK();
  const [riley] = await read<Schema['PersonSummary'][]>(await page.request.get(people));
  const morgan = await record('Morgan Vale', 'morgan@example.test');
  const olena = await record('Олена Коваль', null);
  await expect(
    await page.request.put(`${people}/${morgan.slug}/draft`, {
      headers,
      data: {
        expectedVersion: morgan.version,
        profile: { displayName: 'Unapplied name', contactEmail: 'unapplied@example.test' },
      },
    }),
  ).toBeOK();
  await create('Never applied', 'draft@example.test');

  const url = `${personnelOrigin}/organizations/${slug}/people`;
  const exportPeople = page.getByRole('button', { name: 'Export all people (CSV)', exact: true });
  await page.goto(url);
  await expectScreen(page, url, exportPeople);
  const table = page.getByRole('table', { name: 'People', exact: true });
  await expect(table.getByRole('row')).toHaveCount(5);
  await page.getByRole('textbox', { name: 'Search people', exact: true }).fill('Morgan');
  await expect(table.getByRole('row')).toHaveCount(2);

  const held = deferred();
  await page.route(
    '**/personnel/people/export',
    async (route) => {
      await held.promise;
      await route.continue();
    },
    { times: 1 },
  );
  const downloading = page.waitForEvent('download');
  await exportPeople.click();
  await expect(page.getByRole('button', { name: 'Exporting…', exact: true })).toBeDisabled();
  const activity = page.locator('[role="status"][aria-label="Activity"]');
  await expect(activity).toHaveAttribute('data-state', 'working');
  await page.screenshot({
    path: testInfo.outputPath('people-export-pending.png'),
    animations: 'disabled',
  });
  held.resolve();
  const download = await downloading;
  await expect(exportPeople).toBeEnabled();
  // An export edits nothing. Read once, because an announcement of saved changes would expire.
  expect(await activity.getAttribute('data-state')).toBe('idle');

  expect(download.suggestedFilename()).toMatch(/^umbrine-people-\d{4}-\d{2}-\d{2}\.csv$/);
  const file = testInfo.outputPath(download.suggestedFilename());
  await download.saveAs(file);
  const content = await readFile(file, 'utf8');
  expect(content.startsWith('\uFEFF')).toBe(true);
  const [header, ...rows] = content.slice(1).split('\r\n');
  expect(header).toBe('person_id,person_source_key,display_name,contact_email');
  expect(rows.pop()).toBe('');
  expect(rows.sort()).toEqual(
    [
      `${riley.id},hr-1,"Chen, Riley",`,
      `${morgan.id},,Morgan Vale,morgan@example.test`,
      `${olena.id},,Олена Коваль,`,
    ].sort(),
  );
  await expect(table.getByRole('row')).toHaveCount(2);
  await page.screenshot({
    path: testInfo.outputPath('people-export-filtered-list.png'),
    animations: 'disabled',
  });

  await page.route(
    '**/personnel/people/export',
    (route) =>
      route.fulfill({
        status: 422,
        contentType: 'application/problem+json',
        json: { type: 'urn:umbrine:problem:export.too-many-rows', status: 422 },
      }),
    { times: 1 },
  );
  await exportPeople.click();
  await expect(page.getByRole('alert')).toContainText(
    'No file was created. This export has more than 5,000 rows',
  );
  await page.setViewportSize({ width: 390, height: 844 });
  await expect(exportPeople).toBeVisible();
  await expectNoHorizontalOverflow(page);
  await page.screenshot({
    path: testInfo.outputPath('people-export-limit-mobile.png'),
    animations: 'disabled',
  });
  await page.setViewportSize({ width: 1440, height: 900 });

  await expect(await grant('personnel.people.view', true, 0)).toBeOK();
  await expect(await grant('personnel.people.manage', false, 1)).toBeOK();
  await page.reload();
  await expectScreen(page, url, table);
  await expect(exportPeople).toHaveCount(0);
  const refused = await page.request.post(`${people}/export`, { headers });
  expect(refused.status()).toBe(403);
  await page.screenshot({
    path: testInfo.outputPath('people-export-viewer.png'),
    animations: 'disabled',
  });
});
