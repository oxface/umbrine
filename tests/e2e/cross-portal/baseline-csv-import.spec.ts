import type { components } from '../../../packages/api-client/src/generated/api';
import { personnelOrigin } from '../environment';
import { expect, test, type Locator } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen, openPopup } from '../readiness';

type Schema = components['schemas'];
const peopleHeader = 'person_source_key_v1,display_name,contact_email\r\n';
const structureHeader = 'structure_source_key_v1,kind,name,parent_source_key\r\n';

async function loadPreview(panel: Locator, name: string, csv: string) {
  await panel.getByLabel('CSV file', { exact: true }).setInputFiles({
    name,
    mimeType: 'text/csv',
    buffer: Buffer.from(csv),
  });
  await panel.getByRole('button', { name: 'Preview import', exact: true }).click();
  const table = panel.getByRole('table', { name: 'Import preview', exact: true });
  await expect(table).toBeVisible();
  return table;
}

test('a baseline import previews row errors, applies records and corrects matched people', async ({
  page,
}, testInfo) => {
  test.slow();
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto('/');
  const username = `csv-owner-${Date.now().toString(36)}`;
  const email = `${username}@example.test`;
  await register(page, username, email, { first: 'Jamie', last: 'Rivera' });
  const organizationName = 'Northstar Studio';
  const slug = await createOrganization(page, organizationName);
  const organizationUrl = page.url();
  const base = `/api/organizations/${slug}`;
  const session = await page.request.get('/api/session');
  await expect(session).toBeOK();
  const account: Schema['SessionResponse'] = await session.json();
  const headers = { 'X-CSRF-TOKEN': account.csrfToken };
  const structureTab = page.getByRole('tab', { name: 'Structure', exact: true });
  const openStructureImport = page.getByRole('button', {
    name: 'Import structure from CSV',
    exact: true,
  });
  await structureTab.click();
  await expect(page.getByRole('tab', { name: 'Organizational units', exact: true })).toBeVisible();
  await expect(openStructureImport).toHaveCount(0);
  const forbidden = await page.request.post(`${base}/structure/baseline-import/preview`, {
    headers,
    data: { csv: structureHeader },
  });
  expect(forbidden.status()).toBe(403);

  for (const permission of ['organization.structure.manage', 'personnel.people.manage']) {
    await expect(
      await page.request.put(`${base}/business-grants/${account.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }

  await page.reload();
  await expectScreen(
    page,
    organizationUrl,
    page.getByRole('heading', { name: organizationName, exact: true }),
  );
  await structureTab.click();
  await openStructureImport.click();
  const structure = page.getByRole('dialog', { name: 'Import structure from CSV', exact: true });
  await expect(structure.getByRole('link', { name: 'Download CSV template' })).toHaveAttribute(
    'download',
    'umbrine-structure-v1.csv',
  );
  const validStructure =
    structureHeader +
    'delivery,BusinessUnit,Delivery,\r\nengineering,Department,Engineering,delivery\r\nkyiv,Location,Kyiv,\r\n';
  const invalid = await loadPreview(
    structure,
    'structure-v1.csv',
    validStructure + 'platform,Department,Platform,missing-parent\r\n',
  );
  await expect(
    invalid.getByText(
      'Use an active parent’s source key and place new parents before their children.',
    ),
  ).toBeVisible();
  const applyStructure = structure.getByRole('button', { name: 'Apply import', exact: true });
  await expect(applyStructure).toBeDisabled();
  await page.screenshot({
    path: testInfo.outputPath('structure-import-validation.png'),
    animations: 'disabled',
  });

  const ready = await loadPreview(structure, 'structure-v1.csv', validStructure);
  await expect(ready.getByRole('cell', { name: 'Create', exact: true })).toHaveCount(3);
  await applyStructure.click();
  await expectSaved(structure);
  await structure.getByRole('button', { name: 'Close', exact: true }).click();
  await expect(structure).toBeHidden();
  const units = page.getByRole('table', { name: 'Organizational units', exact: true });
  await expect(
    units.getByRole('row', { name: /Engineering/ }).getByText('Delivery (Business unit)'),
  ).toBeVisible();
  await page.getByRole('tab', { name: 'Structure tree', exact: true }).click();
  await expect(
    page
      .getByRole('tabpanel', { name: 'Structure tree', exact: true })
      .getByRole('button', { name: 'Delivery', exact: true }),
  ).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('structure-import-tree.png'),
    animations: 'disabled',
  });
  await page.getByRole('tab', { name: 'Locations', exact: true }).click();
  await expect(page.getByRole('table', { name: 'Locations' }).getByText('Kyiv')).toBeVisible();

  const peopleUrl = `${personnelOrigin}/organizations/${slug}/people`;
  await page.goto(peopleUrl);
  const imports = page.getByRole('button', { name: 'Import CSV', exact: true });
  await expectScreen(page, peopleUrl, imports);
  await openPopup(imports, page.getByRole('menu'));
  await page.getByRole('menuitem', { name: 'Import people from CSV', exact: true }).click();
  const people = page.getByRole('dialog', { name: 'Import people from CSV', exact: true });
  const csv = peopleHeader + `hr-1,"Chen, Riley",${email}\r\nhr-2,Morgan Vale,\r\n`;
  const proposed = await loadPreview(people, 'people-v1.csv', csv);
  await expect(proposed.getByRole('cell', { name: 'Create', exact: true })).toHaveCount(2);
  await page.screenshot({
    path: testInfo.outputPath('personnel-import-preview.png'),
    animations: 'disabled',
  });

  const applyPeople = people.getByRole('button', { name: 'Apply import', exact: true });
  await applyPeople.click();
  await expectSaved(people);
  const before = await page.request.get(`${base}/personnel/people`);
  await expect(before).toBeOK();
  const records: Schema['PersonSummary'][] = await before.json();
  const original = records.find((record) => record.displayName === 'Chen, Riley')!;

  const unchanged = await loadPreview(people, 'people-v1.csv', csv);
  await expect(unchanged.getByRole('cell', { name: 'Unchanged', exact: true })).toHaveCount(2);
  await expect(applyPeople).toBeDisabled();
  const correction = peopleHeader + 'hr-1,Riley Chen,riley@example.test\r\n';
  const corrected = await loadPreview(people, 'people-correction.csv', correction);
  await expect(corrected.getByRole('cell', { name: 'Update', exact: true })).toBeVisible();
  await applyPeople.click();
  await expectSaved(people);
  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
  const mobileRow = people.getByRole('listitem');
  await expect(mobileRow.getByText('Updated', { exact: true })).toBeVisible();
  await expect(mobileRow.getByText('Source key hr-1', { exact: true })).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('personnel-import-correction-mobile.png'),
    animations: 'disabled',
  });
  await people.getByRole('button', { name: 'Close', exact: true }).click();
  await expect(people).toBeHidden();

  const after = await page.request.get(`${base}/personnel/people`);
  await expect(after).toBeOK();
  const updated: Schema['PersonSummary'][] = await after.json();
  expect(updated).toHaveLength(2);
  expect(updated.find((record) => record.id === original.id)?.displayName).toBe('Riley Chen');
  const profile = await page.request.get(`${base}/personnel/people/${original.slug}`);
  await expect(profile).toBeOK();
  const record: Schema['PersonDetail'] = await profile.json();
  expect(record.linkedAccount ?? null).toBeNull();

  const personBase = `${base}/personnel/people/${original.slug}`;
  const employmentUrl = `${peopleUrl}/${original.slug}?tab=employment`;
  await page.goto(employmentUrl);
  const employment = page.getByRole('region', { name: 'Employment', exact: true });
  await expectScreen(page, employmentUrl, employment);
  await expect(employment.getByText('No employment periods recorded.')).toBeVisible();
  const recordExisting = employment.getByRole('button', { name: 'Record existing employment' });
  await recordExisting.click();
  const intake = page.getByRole('dialog', { name: 'Record existing employment' });
  const saveEmployment = intake.getByRole('button', { name: 'Save existing employment' });
  await intake.getByLabel('First day of employment').fill('2024-01-15');
  await expect(saveEmployment).toBeDisabled();
  const source = intake.getByRole('combobox', { name: 'Verification source' });
  await source.fill('Previous HR system');
  await chooseOption(source, page.getByRole('option', { name: 'Previous HR system' }));
  await saveEmployment.click();
  await expectSaved(employment);
  await expect(intake).toBeHidden();
  await expect(employment.getByText('Previous HR system')).toBeVisible();
  await expect(recordExisting).toHaveCount(0);
  await expectNoHorizontalOverflow(page);

  const departure = employment.getByRole('button', { name: 'Record employment end' });
  await expect(departure).toHaveCount(0);
  for (const permission of ['personnel.people.assign-hr', 'personnel.offboarding.manage']) {
    await expect(
      await page.request.put(`${base}/business-grants/${account.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }
  await expect(
    await page.request.put(`${personBase}/responsible-hr`, {
      headers,
      data: { userId: account.user.id, isAssigned: true, expectedVersion: record.version },
    }),
  ).toBeOK();
  await page.reload();
  await expectScreen(page, employmentUrl, departure);
  await departure.click();
  const ending = page.getByRole('dialog', { name: 'Record employment end' });
  await ending.getByLabel('Last day of employment').fill('2025-02-14');
  const reason = ending.getByRole('combobox', { name: 'Departure reason' });
  await reason.fill('Resignation');
  await chooseOption(reason, page.getByRole('option', { name: 'Resignation', exact: true }));
  await ending.getByRole('button', { name: 'Save employment end' }).click();
  await expectSaved(employment);
  await employment.getByRole('button', { name: 'Open offboarding' }).click();
  await expect(page.getByRole('heading', { name: 'Offboarding', exact: true })).toBeVisible();
});
