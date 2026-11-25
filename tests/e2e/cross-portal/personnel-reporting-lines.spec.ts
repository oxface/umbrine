import type { components } from '../../../packages/api-client/src/generated/api';
import { organizationOrigin, personnelOrigin } from '../environment';
import { expect, test } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen } from '../readiness';

type Schema = components['schemas'];

function dateOffset(day: string, offset: number) {
  const date = new Date(`${day}T00:00:00Z`);
  date.setUTCDate(date.getUTCDate() + offset);
  return date.toISOString().slice(0, 10);
}

test('Personnel records and cancels a handover while rejecting a circular reporting line', async ({
  page: organizationPage,
}, testInfo) => {
  test.setTimeout(120_000);
  await organizationPage.goto(organizationOrigin);
  await register(organizationPage, `reporting-lines-${Date.now()}`);
  const slug = await createOrganization(organizationPage, 'Aster Studio');
  const root = `/api/organizations/${slug}`;
  const response = await organizationPage.request.get('/api/session');
  await expect(response).toBeOK();
  const session: Schema['SessionResponse'] = await response.json();
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };

  async function grant(permission: string) {
    await expect(
      await organizationPage.request.put(`${root}/business-grants/${session.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }
  await grant('personnel.people.manage');

  async function createPerson(displayName: string): Promise<Schema['PersonDetail']> {
    const response = await organizationPage.request.post(`${root}/personnel/people`, {
      headers,
      data: { displayName, contactEmail: null },
    });
    await expect(response).toBeOK();
    const draft: Schema['PersonDetail'] = await response.json();
    const applied = await organizationPage.request.post(
      `${root}/personnel/people/${draft.slug}/apply`,
      { headers, data: { expectedVersion: draft.version } },
    );
    await expect(applied).toBeOK();
    return applied.json();
  }
  const riley = await createPerson('Riley Morgan');
  const jordan = await createPerson('Jordan Vale');
  await createPerson('Taylor Lane');

  const address = (person: Schema['PersonDetail']) =>
    `${personnelOrigin}/organizations/${slug}/people/${person.slug}?tab=managers`;
  const page = await organizationPage.context().newPage();
  await page.setViewportSize({ width: 1440, height: 960 });
  const tab = page.getByRole('tabpanel', { name: 'Managers', exact: true });
  const record = tab.getByRole('button', { name: 'Assign direct manager', exact: true });
  const table = tab.getByRole('table', { name: 'Managers', exact: true });
  const editor = page.getByRole('dialog', { name: 'Assign direct manager', exact: true });
  const manager = editor.getByRole('combobox', { name: 'Direct manager', exact: true });
  const firstDay = editor.getByLabel('First day', { exact: true });
  const save = editor.getByRole('button', { name: 'Save manager assignment', exact: true });

  const rileyHeading = page.getByRole('heading', { name: 'Riley Morgan', exact: true });
  await page.goto(address(riley));
  await expectScreen(page, address(riley), rileyHeading);
  await expect(tab.getByText('No manager assignments recorded.')).toBeVisible();
  await expect(record).toHaveCount(0);
  await grant('personnel.people.manage-reporting-lines');
  await page.reload();
  await expectScreen(page, address(riley), rileyHeading);

  async function selectManager(name: string) {
    await manager.fill(name);
    await chooseOption(manager, page.getByRole('option', { name: new RegExp(name) }));
  }

  await record.click();
  const today = await firstDay.inputValue();
  await selectManager('Jordan Vale');
  await firstDay.fill(dateOffset(today, -30));
  await save.click();
  await expectSaved(tab);
  const current = table.getByRole('row', { name: /Jordan Vale.*Current/ });
  await expect(current).toBeVisible();

  await record.click();
  await selectManager('Taylor Lane');
  await firstDay.fill(dateOffset(today, 14));
  await expect(editor.getByText(/Jordan Vale will stop being the direct manager/)).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('reporting-line-handover.png'),
    animations: 'disabled',
  });
  await save.click();
  await expectSaved(tab);
  const scheduled = table.getByRole('row', { name: /Taylor Lane.*Scheduled/ });
  await expect(scheduled).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('reporting-line-timeline.png'),
    animations: 'disabled',
  });

  await current.getByRole('link', { name: 'Jordan Vale', exact: true }).click();
  await expectScreen(
    page,
    address(jordan),
    page.getByRole('heading', { name: 'Jordan Vale', exact: true }),
  );
  const reports = tab.getByRole('region', { name: 'Current direct reports', exact: true });
  const directReport = reports.getByRole('link', { name: 'Riley Morgan', exact: true });
  await expect(directReport).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('reporting-line-direct-reports.png'),
    animations: 'disabled',
  });
  await record.click();
  await selectManager('Riley Morgan');
  await save.click();
  await expect(editor.getByRole('alert')).toContainText('would create a circular management chain');
  await page.screenshot({
    path: testInfo.outputPath('reporting-line-cycle-blocked.png'),
    animations: 'disabled',
  });
  await editor.getByRole('button', { name: 'Cancel', exact: true }).click();
  await directReport.click();
  await expectScreen(page, address(riley), rileyHeading);

  await scheduled.getByRole('button', { name: 'Cancel assignment', exact: true }).click();
  const cancellation = page.getByRole('dialog', { name: 'Cancel assignment', exact: true });
  await cancellation.getByRole('button', { name: 'Cancel assignment', exact: true }).click();
  await expectSaved(tab);
  await expect(table.getByRole('row', { name: /Jordan Vale.*Open.*Current/ })).toBeVisible();
  await expect(table.getByRole('row', { name: /Taylor Lane.*Cancelled/ })).toBeVisible();
  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
  await page.getByRole('tab', { name: 'Managers', exact: true }).scrollIntoViewIfNeeded();
  await page.screenshot({
    path: testInfo.outputPath('reporting-line-mobile.png'),
    animations: 'disabled',
  });

  await page.setViewportSize({ width: 1440, height: 960 });
  await page.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(page.getByText('Manager handover recorded', { exact: true })).toBeVisible();
  await expect(page.getByText('Manager assignment cancelled', { exact: true })).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('reporting-line-history.png'),
    animations: 'disabled',
  });
});
