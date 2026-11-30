import { readFileSync } from 'node:fs';
import type { components } from '../../../packages/api-client/src/generated/api';
import { personnelOrigin } from '../environment';
import { expect, test, type Locator } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen, openPopup } from '../readiness';

type Schema = components['schemas'];
const peopleHeader = 'person_source_key_v1,display_name,contact_email\n';
const employmentHeader = 'person_source_key_v1,starts_on,verification_source\n';

async function loadPreview(panel: Locator, csv: string) {
  await panel.getByLabel('CSV file', { exact: true }).setInputFiles({
    name: 'umbrine-employment-v1.csv',
    mimeType: 'text/csv',
    buffer: Buffer.from(csv),
  });
  await panel.getByRole('button', { name: 'Preview import', exact: true }).click();
  const table = panel.getByRole('table', { name: 'Import preview', exact: true });
  await expect(table).toBeVisible();
  return table;
}

test('HR imports verified employment for 330 people, recovers a lost Apply and opens offboarding', async ({
  page,
}) => {
  test.slow();
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto('/');
  const username = `employment-import-${Date.now().toString(36)}`;
  await register(page, username, `${username}@example.test`, { first: 'Nerith', last: 'Vale' });
  const slug = await createOrganization(page, 'Orlith Vale Software');
  const root = `/api/organizations/${slug}`;
  const personnel = `${root}/personnel/people`;
  const session = await page.request.get('/api/session');
  await expect(session).toBeOK();
  const account: Schema['SessionResponse'] = await session.json();
  const headers = { 'X-CSRF-TOKEN': account.csrfToken };
  const denied = await page.request.post(`${personnel}/baseline-import/employment/preview`, {
    headers,
    data: { csv: employmentHeader },
  });
  expect(denied.status()).toBe(403);

  for (const permission of [
    'personnel.people.manage',
    'personnel.people.assign-hr',
    'personnel.offboarding.manage',
    'personnel.offboarding.maintain-presets',
  ]) {
    await expect(
      await page.request.put(`${root}/business-grants/${account.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }

  const [, ...roster] = readFileSync(
    new URL('./fixtures/orlith-vale-people.csv', import.meta.url),
    {
      encoding: 'utf8',
    },
  )
    .trimEnd()
    .split('\n');
  const batches = [roster.slice(0, 200), roster.slice(200)];
  for (const batch of batches) {
    const csv = peopleHeader + batch.join('\n') + '\n';
    const response = await page.request.post(`${personnel}/baseline-import/preview`, {
      headers,
      data: { csv },
    });
    await expect(response).toBeOK();
    const preview: Schema['BaselineImportPreview'] = await response.json();
    expect(preview.revision).toBeTruthy();
    await expect(
      await page.request.post(`${personnel}/baseline-import/apply`, {
        headers,
        data: { csv, revision: preview.revision },
      }),
    ).toBeOK();
  }

  const peopleUrl = `${personnelOrigin}/organizations/${slug}/people`;
  await page.goto(peopleUrl);
  const importMenu = page.getByRole('button', { name: 'Import CSV', exact: true });
  const menu = page.getByRole('menu');
  const title = 'Import verified employment from CSV';
  await expectScreen(page, peopleUrl, importMenu);
  await openPopup(importMenu, menu);
  await menu.getByRole('menuitem', { name: title, exact: true }).click();
  const panel = page.getByRole('dialog', { name: title, exact: true });
  const apply = panel.getByRole('button', { name: 'Apply import', exact: true });
  await expect(panel.getByRole('link', { name: 'Download CSV template' })).toHaveAttribute(
    'download',
    'umbrine-employment-v1.csv',
  );

  const [first, second] = batches.map(
    (batch) =>
      employmentHeader +
      batch.map((profile) => `${profile.split(',', 1)[0]},2025-01-15,PreviousHrSystem\n`).join(''),
  );
  const invalid = await loadPreview(panel, first.replace('ov-127,2025-01-15', 'ov-127,2099-01-15'));
  await expect(
    invalid.getByRole('row', { name: /ov-127/ }).getByText(/first day on or before today/),
  ).toBeVisible();
  await expect(apply).toBeDisabled();
  const corrected = await loadPreview(panel, first);
  await expect(corrected.getByRole('cell', { name: 'Create', exact: true })).toHaveCount(200);
  await apply.click();
  await expectSaved(panel);

  const remaining = await loadPreview(panel, second);
  await expect(remaining.getByRole('cell', { name: 'Create', exact: true })).toHaveCount(130);
  await page.route(
    '**/baseline-import/employment/apply',
    async (route) => {
      const saved = await route.fetch();
      expect(saved.ok()).toBeTruthy();
      await route.abort('failed');
    },
    { times: 1 },
  );
  await apply.click();
  await expect(panel.getByText('Preview the file again before applying.')).toBeVisible();
  await panel.getByRole('button', { name: 'Preview import', exact: true }).click();
  const replay = panel.getByRole('table', { name: 'Import preview', exact: true });
  await expect(replay.getByRole('cell', { name: 'Unchanged', exact: true })).toHaveCount(130);
  await expect(apply).toBeDisabled();
  await page.setViewportSize({ width: 390, height: 844 });
  await expect(panel.getByText('Source key ov-201', { exact: true })).toBeVisible();
  await expectNoHorizontalOverflow(page);
  await panel.getByRole('button', { name: 'Close', exact: true }).click();
  await page.setViewportSize({ width: 1440, height: 1000 });

  const recordsResponse = await page.request.get(personnel);
  await expect(recordsResponse).toBeOK();
  const records: Schema['PersonSummary'][] = await recordsResponse.json();
  const sample = records.find((record) => record.displayName === 'Torvan Pellin')!;
  const personUrl = `${personnel}/${sample.slug}`;
  const detailResponse = await page.request.get(personUrl);
  await expect(detailResponse).toBeOK();
  const detail: Schema['PersonDetail'] = await detailResponse.json();
  await expect(
    await page.request.post(`${root}/personnel/offboarding/presets`, {
      headers,
      data: {
        name: 'Migration departure',
        activities: [{ title: 'Return badge', workingDayOffset: 0, kind: 'External' }],
        expectedVersion: 0,
      } satisfies Schema['SaveChecklistPreset'],
    }),
  ).toBeOK();
  await expect(
    await page.request.put(`${personUrl}/responsible-hr`, {
      headers,
      data: { userId: account.user.id, isAssigned: true, expectedVersion: detail.version },
    }),
  ).toBeOK();
  const employmentUrl = `${peopleUrl}/${sample.slug}?tab=employment`;
  await page.goto(employmentUrl);
  const employment = page.getByRole('region', { name: 'Employment', exact: true });
  await expectScreen(page, employmentUrl, employment);
  await expect(employment.getByText('Previous HR system')).toBeVisible();
  await employment.getByRole('button', { name: 'Record employment end' }).click();
  const ending = page.getByRole('dialog', { name: 'Record employment end' });
  await ending.getByLabel('Last day of employment').fill('2025-02-14');
  const reason = ending.getByRole('combobox', { name: 'Departure reason' });
  await reason.fill('Resignation');
  await chooseOption(reason, page.getByRole('option', { name: 'Resignation', exact: true }));
  await ending.getByRole('button', { name: 'Save employment end' }).click();
  await expectSaved(employment);
  await employment.getByRole('button', { name: 'Open offboarding' }).click();
  await expect(
    page.getByText('Last day of employment · Feb 14, 2025', { exact: true }),
  ).toBeVisible();
  const preset = page.getByRole('combobox', { name: 'Preset', exact: true });
  await preset.fill('Migration departure');
  await chooseOption(
    preset,
    page.getByRole('option', { name: 'Migration departure', exact: true }),
  );
  await page.getByRole('button', { name: 'Create offboarding draft', exact: true }).click();
  const activities = page.getByRole('table', { name: 'Offboarding activities', exact: true });
  await expect(activities.getByRole('cell', { name: 'Return badge', exact: true })).toBeVisible();
});
