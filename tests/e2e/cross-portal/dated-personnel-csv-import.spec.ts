import type { components } from '../../../packages/api-client/src/generated/api';
import { personnelOrigin } from '../environment';
import { expect, test, type Locator } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { expectSaved, expectScreen, openPopup } from '../readiness';

type Schema = components['schemas'];
const people = 'person_source_key_v1,display_name,contact_email\n';
const structure = 'structure_source_key_v1,kind,name,parent_source_key\n';
const affiliations =
  'affiliation_source_key_v1,person_source_key,structure_source_key,starts_on,ends_on\n';
const managers =
  'manager_assignment_source_key_v1,person_source_key,manager_source_key,starts_on,ends_on\n';

async function loadPreview(panel: Locator, file: string, csv: string) {
  await panel.getByLabel('CSV file', { exact: true }).setInputFiles({
    name: file,
    mimeType: 'text/csv',
    buffer: Buffer.from(csv),
  });
  await panel.getByRole('button', { name: 'Preview import', exact: true }).click();
  const results = panel.getByRole('table', { name: 'Import preview', exact: true });
  await expect(results).toBeVisible();
  return results;
}

test('dated CSV imports create affiliations, flag manager cycles and apply a matched correction', async ({
  page,
}, testInfo) => {
  test.slow();
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto('/');
  const username = `relationship-owner-${Date.now().toString(36)}`;
  await register(page, username, `${username}@example.test`, { first: 'Jamie', last: 'Rivera' });
  const slug = await createOrganization(page, 'Harbor Studio');
  const root = `/api/organizations/${slug}`;
  const response = await page.request.get('/api/session');
  await expect(response).toBeOK();
  const account: Schema['SessionResponse'] = await response.json();
  const headers = { 'X-CSRF-TOKEN': account.csrfToken };
  const post = (path: string, data: unknown) =>
    page.request.post(`${root}${path}`, { headers, data });

  for (const permission of [
    'personnel.people.manage',
    'organization.structure.manage',
    'personnel.people.manage-affiliations',
  ]) {
    await expect(
      await page.request.put(`${root}/business-grants/${account.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }

  const base = '/personnel/people/baseline-import';
  async function seed(path: string, csv: string) {
    const preview = await post(`${path}/preview`, { csv });
    await expect(preview).toBeOK();
    const result: Schema['BaselineImportPreview'] = await preview.json();
    expect(result.revision).toBeTruthy();
    await expect(await post(`${path}/apply`, { csv, revision: result.revision })).toBeOK();
  }

  await seed(base, people + 'riley,Riley Chen,\njordan,Jordan Vale,\ntaylor,Taylor Lane,\n');
  await seed(
    '/structure/baseline-import',
    structure + 'eng,Department,Engineering,\nkyiv,Location,Kyiv,\n',
  );
  const recordsResponse = await page.request.get(`${root}/personnel/people`);
  await expect(recordsResponse).toBeOK();
  const records: Schema['PersonSummary'][] = await recordsResponse.json();
  const riley = records.find((person) => person.displayName === 'Riley Chen')!;
  expect((await post(`${base}/managers/preview`, { csv: managers })).status()).toBe(403);

  const peopleUrl = `${personnelOrigin}/organizations/${slug}/people`;
  await page.goto(peopleUrl);
  const importMenu = page.getByRole('button', { name: 'Import CSV', exact: true });
  const menu = page.getByRole('menu');
  const affiliationTitle = 'Import affiliations from CSV';
  const managerTitle = 'Import manager assignments from CSV';
  await expectScreen(page, peopleUrl, importMenu);
  await openPopup(importMenu, menu);
  await expect(menu.getByRole('menuitem', { name: managerTitle })).toHaveCount(0);
  await menu.getByRole('menuitem', { name: affiliationTitle, exact: true }).click();
  const affiliationPanel = page.getByRole('dialog', { name: affiliationTitle, exact: true });
  const proposed = await loadPreview(
    affiliationPanel,
    'affiliations-v1.csv',
    affiliations + 'riley-eng,riley,eng,2025-01-01,\nriley-kyiv,riley,kyiv,2025-01-01,\n',
  );
  await expect(proposed.getByRole('cell', { name: 'Create', exact: true })).toHaveCount(2);
  await page.screenshot({
    path: testInfo.outputPath('dated-affiliations-preview.png'),
    animations: 'disabled',
  });
  await affiliationPanel.getByRole('button', { name: 'Apply import', exact: true }).click();
  await expectSaved(affiliationPanel);

  const profile = `${peopleUrl}/${riley.slug}`;
  const affiliationPage = `${profile}?tab=affiliations`;
  await page.goto(affiliationPage);
  const affiliationTable = page.getByRole('table', { name: 'Affiliations', exact: true });
  await expectScreen(page, affiliationPage, affiliationTable);
  await expect(affiliationTable.getByRole('row', { name: /Engineering.*Current/ })).toBeVisible();
  await expect(affiliationTable.getByRole('row', { name: /Kyiv.*Current/ })).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('imported-affiliations-timeline.png'),
    animations: 'disabled',
  });

  await expect(
    await page.request.put(`${root}/business-grants/${account.user.id}`, {
      headers,
      data: {
        permission: 'personnel.people.manage-reporting-lines',
        isGranted: true,
        expectedVersion: 0,
      },
    }),
  ).toBeOK();
  await page.goto(peopleUrl);
  await expectScreen(page, peopleUrl, importMenu);
  await openPopup(importMenu, menu);
  await menu.getByRole('menuitem', { name: managerTitle, exact: true }).click();
  const managerPanel = page.getByRole('dialog', { name: managerTitle, exact: true });
  const valid = managers + 'riley-manager,riley,jordan,2025-01-01,\n';
  const invalid = await loadPreview(
    managerPanel,
    'managers-v1.csv',
    valid + 'jordan-manager,jordan,riley,2025-01-01,\n',
  );
  await expect(invalid.getByText(/circular management chain/)).toHaveCount(2);
  const apply = managerPanel.getByRole('button', { name: 'Apply import', exact: true });
  await expect(apply).toBeDisabled();
  await page.screenshot({
    path: testInfo.outputPath('manager-import-cycle.png'),
    animations: 'disabled',
  });

  const ready = await loadPreview(managerPanel, 'managers-v1.csv', valid);
  await expect(ready.getByRole('cell', { name: 'Create', exact: true })).toBeVisible();
  await apply.click();
  await expectSaved(managerPanel);
  const correction = await loadPreview(
    managerPanel,
    'manager-correction.csv',
    managers + 'riley-manager,riley,taylor,2025-01-01,\n',
  );
  await expect(correction.getByRole('cell', { name: 'Update', exact: true })).toBeVisible();
  await apply.click();
  await expectSaved(managerPanel);

  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
  await expect(
    managerPanel.getByRole('listitem').getByText('Source key riley-manager'),
  ).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('manager-correction-mobile.png'),
    animations: 'disabled',
  });
  await page.setViewportSize({ width: 1440, height: 1000 });
  const managerPage = `${profile}?tab=managers`;
  await page.goto(managerPage);
  const managerTable = page.getByRole('table', { name: 'Managers', exact: true });
  await expectScreen(page, managerPage, managerTable);
  await expect(managerTable.getByRole('row', { name: /Taylor Lane.*Current/ })).toBeVisible();
  await expect(managerTable.getByRole('row', { name: /Jordan Vale/ })).toHaveCount(0);
  await page.screenshot({
    path: testInfo.outputPath('imported-managers-timeline.png'),
    animations: 'disabled',
  });
});
