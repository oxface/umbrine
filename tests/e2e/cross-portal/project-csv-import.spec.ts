import type { components } from '../../../packages/api-client/src/generated/api';
import { projectsOrigin } from '../environment';
import { expect, test, type Locator } from '../fixtures';
import { register } from '../identity';
import { createOrganization } from '../organizations';
import { expectNoHorizontalOverflow } from '../layout';
import { expectSaved, expectScreen, openPopup } from '../readiness';

type Schema = components['schemas'];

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

async function applyImport(panel: Locator) {
  await panel.getByRole('button', { name: 'Apply import', exact: true }).click();
  await expectSaved(panel);
}

test('Projects CSV imports link customer projects and correct dated assignments', async ({
  page,
}, testInfo) => {
  test.slow();
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto('/');
  await register(page, `project-import-owner-${Date.now().toString(36)}`);
  const slug = await createOrganization(page, 'Harbor Studio');
  const api = `/api/organizations/${slug}`;
  const sessionResponse = await page.request.get('/api/session');
  await expect(sessionResponse).toBeOK();
  const account: Schema['SessionResponse'] = await sessionResponse.json();
  const headers = { 'X-CSRF-TOKEN': account.csrfToken };
  for (const permission of [
    'projects.catalogue.manage',
    'projects.assignments.manage',
    'personnel.people.manage',
  ]) {
    await expect(
      await page.request.put(`${api}/business-grants/${account.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }

  const peopleImport = `${api}/personnel/people/baseline-import`;
  const csv =
    'person_source_key_v1,display_name,contact_email\nriley,Riley Chen,\nmorgan,Morgan Vale,\n';
  const peoplePreview = await page.request.post(`${peopleImport}/preview`, {
    headers,
    data: { csv },
  });
  await expect(peoplePreview).toBeOK();
  const { revision }: Schema['BaselineImportPreview'] = await peoplePreview.json();
  expect(revision).toBeTruthy();
  await expect(
    await page.request.post(`${peopleImport}/apply`, { headers, data: { csv, revision } }),
  ).toBeOK();

  const portal = `${projectsOrigin}/organizations/${slug}`;
  const accountsUrl = `${portal}/customer-accounts`;
  const accountsTitle = 'Import customer accounts from CSV';
  await page.goto(accountsUrl);
  const accountImport = page.getByRole('button', { name: accountsTitle, exact: true });
  await expectScreen(page, accountsUrl, accountImport);
  await accountImport.click();
  const accountsPanel = page.getByRole('dialog', { name: accountsTitle, exact: true });
  const accountRows = await loadPreview(
    accountsPanel,
    'customer-accounts.csv',
    'customer_account_source_key_v1,name\nnorthstar,Northstar Labs\n',
  );
  await expect(
    accountRows.getByRole('row', { name: /northstar.*Northstar Labs.*Create/ }),
  ).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('customer-account-import-preview.png'),
    animations: 'disabled',
  });
  await applyImport(accountsPanel);

  const projectsUrl = `${portal}/projects`;
  const importMenu = page.getByRole('button', { name: 'Import CSV', exact: true });
  const menu = page.getByRole('menu');
  async function openImport(title: string) {
    await expectScreen(page, projectsUrl, importMenu);
    await openPopup(importMenu, menu);
    await menu.getByRole('menuitem', { name: title, exact: true }).click();
    return page.getByRole('dialog', { name: title, exact: true });
  }

  await page.goto(projectsUrl);
  const projectsPanel = await openImport('Import projects from CSV');
  const projectRows = await loadPreview(
    projectsPanel,
    'projects.csv',
    'project_source_key_v1,name,customer_account_source_key\natlas,Atlas Delivery,northstar\nmentoring,Internal Mentoring,\n',
  );
  await expect(
    projectRows.getByRole('row', { name: /Atlas Delivery.*Northstar Labs/ }),
  ).toBeVisible();
  await expect(projectRows.getByRole('cell', { name: 'Create', exact: true })).toHaveCount(2);
  await page.screenshot({
    path: testInfo.outputPath('project-import-preview.png'),
    animations: 'disabled',
  });
  await applyImport(projectsPanel);
  await projectsPanel.getByRole('button', { name: 'Close', exact: true }).click();
  const atlasRow = page
    .getByRole('table', { name: 'Projects', exact: true })
    .getByRole('row', { name: /Atlas Delivery.*Northstar Labs/ });
  await expect(atlasRow).toBeVisible();

  const assignments = await openImport('Import assignments from CSV');
  const template =
    'project_assignment_source_key_v1,project_source_key,person_source_key,responsibility,starts_on,ends_on\n';
  const valid =
    template +
    'atlas-riley,atlas,riley,Platform Engineer,2025-01-06,\natlas-morgan,atlas,morgan,QA Engineer,2025-02-03,\n';
  const invalid = await loadPreview(
    assignments,
    'assignments-with-errors.csv',
    valid +
      'atlas-unknown,atlas,unknown,Design Lead,2025-01-06,\n' +
      'atlas-backward,atlas,riley,Discovery Lead,2025-06-01,2025-05-01\n',
  );
  await expect(
    invalid.getByText('Use the source key of an imported Personnel profile.'),
  ).toBeVisible();
  await expect(invalid.getByRole('cell', { name: 'Error', exact: true })).toHaveCount(2);
  await expect(
    assignments.getByRole('button', { name: 'Apply import', exact: true }),
  ).toBeDisabled();
  await page.screenshot({
    path: testInfo.outputPath('assignment-import-validation.png'),
    animations: 'disabled',
  });

  const ready = await loadPreview(assignments, 'assignments.csv', valid);
  await expect(ready.getByRole('cell', { name: 'Create', exact: true })).toHaveCount(2);
  await applyImport(assignments);
  const corrected = await loadPreview(
    assignments,
    'assignment-correction.csv',
    template + 'atlas-riley,atlas,riley,Delivery Lead,2025-01-06,2025-04-30\n',
  );
  await expect(corrected.getByRole('cell', { name: 'Update', exact: true })).toBeVisible();
  await applyImport(assignments);
  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
  await expect(assignments.getByRole('listitem').getByText('Source key atlas-riley')).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('assignment-correction-mobile.png'),
    animations: 'disabled',
  });

  await page.setViewportSize({ width: 1440, height: 1000 });
  await assignments.getByRole('button', { name: 'Close', exact: true }).click();
  await atlasRow.getByRole('link', { name: 'Atlas Delivery', exact: true }).click();
  await page.getByRole('tab', { name: 'Assignments', exact: true }).click();
  const table = page.getByRole('table', { name: 'Assignments', exact: true });
  await expect(table.getByRole('row', { name: /Morgan Vale.*QA Engineer/ })).toBeVisible();
  const riley = table.getByRole('row', { name: /Riley Chen.*Delivery Lead/ });
  await expect(riley).toBeVisible();
  await expect(riley.locator('time[datetime="2025-01-06"]')).toBeVisible();
  await expect(riley.locator('time[datetime="2025-04-30"]')).toBeVisible();
  await expect(table.getByRole('row', { name: /Platform Engineer/ })).toHaveCount(0);
  await page.screenshot({
    path: testInfo.outputPath('imported-project-assignments.png'),
    animations: 'disabled',
  });
});
