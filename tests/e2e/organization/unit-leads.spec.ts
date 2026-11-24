import type { components } from '../../../packages/api-client/src/generated/api';
import { expect, test, type Locator, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen } from '../readiness';

type Schema = components['schemas'];

async function expectAlignedStart(items: Locator, count: number) {
  await expect(items).toHaveCount(count);
  await expect
    .poll(async () => {
      const starts = await items.evaluateAll((elements) =>
        elements.map((element) => element.getBoundingClientRect().left),
      );
      return Math.max(...starts) - Math.min(...starts);
    })
    .toBeLessThanOrEqual(1);
}

async function recordPerson(
  page: Page,
  root: string,
  headers: Record<string, string>,
  displayName: string,
) {
  const created = await page.request.post(`${root}/personnel/people`, {
    headers,
    data: { displayName, contactEmail: null },
  });
  await expect(created).toBeOK();
  const person: Schema['PersonDetail'] = await created.json();
  await expect(
    await page.request.post(`${root}/personnel/people/${person.slug}/apply`, {
      headers,
      data: { expectedVersion: person.version },
    }),
  ).toBeOK();
}

test('an organization member views the hierarchy and a lead assignee schedules a handover', async ({
  page,
}, testInfo) => {
  test.slow();
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto('/');
  await register(page, `unit-leads-${Date.now()}`);
  const name = 'Aster Studio';
  const slug = await createOrganization(page, name);
  const organizationUrl = page.url();
  const root = `/api/organizations/${slug}`;
  const sessionResponse = await page.request.get('/api/session');
  await expect(sessionResponse).toBeOK();
  const session: Schema['SessionResponse'] = await sessionResponse.json();
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const grant = async (permission: string) => {
    await expect(
      await page.request.put(`${root}/business-grants/${session.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  };
  await grant('organization.structure.manage');
  await grant('personnel.people.manage');
  await recordPerson(page, root, headers, 'Riley Morgan');
  await recordPerson(page, root, headers, 'Casey Lee');

  const createUnit = async (data: Schema['CreateStructureDefinition']) => {
    const response = await page.request.post(`${root}/structure/definitions`, { headers, data });
    await expect(response).toBeOK();
    return (await response.json()) as Schema['OrganizationStructureWorkspace'];
  };
  const first = await createUnit({
    name: 'Consulting',
    kind: 'BusinessUnit',
    parentId: null,
    expectedVersion: 0,
  });
  const second = await createUnit({
    name: 'Engineering',
    kind: 'Department',
    parentId: first.definitions[0].id,
    expectedVersion: first.version,
  });
  await createUnit({
    name: 'Finance',
    kind: 'Department',
    parentId: null,
    expectedVersion: second.version,
  });
  const structure = page.getByRole('tab', { name: 'Structure', exact: true });
  const tree = page.getByRole('tab', { name: 'Structure tree', exact: true });
  const outline = page.getByRole('list', { name: 'Unit hierarchy', exact: true });
  const engineering = outline.getByRole('button', { name: 'Engineering', exact: true });
  const drawer = page.getByRole('dialog', { name: 'Engineering', exact: true });
  const schedule = drawer.getByRole('button', { name: 'Schedule lead', exact: true });
  await page.reload();
  await expectScreen(page, organizationUrl, page.getByRole('heading', { name, exact: true }));
  await structure.click();
  await tree.click();
  await engineering.click();
  await expect(drawer.getByText('Lead vacant', { exact: true })).toBeVisible();
  await expect(schedule).toHaveCount(0);
  await drawer.getByRole('button', { name: 'Close', exact: true }).click();

  await grant('organization.structure.assign-unit-leads');
  await page.reload();
  await expectScreen(page, organizationUrl, page.getByRole('heading', { name, exact: true }));
  await structure.click();
  await tree.click();
  const branch = outline.getByRole('button', {
    name: 'Toggle units under Consulting',
    exact: true,
  });
  await branch.click();
  await expect(engineering).toBeHidden();
  await branch.click();
  await engineering.click();

  async function chooseLead(person: string, title: string) {
    await schedule.click();
    const selector = drawer.getByRole('combobox', { name: 'Personnel record', exact: true });
    await selector.click();
    await chooseOption(selector, page.getByRole('option', { name: person, exact: true }));
    await drawer.getByLabel('Lead title (optional)', { exact: true }).fill(title);
  }
  const save = drawer.getByRole('button', { name: 'Save assignment', exact: true });
  await chooseLead('Riley Morgan', 'Department Manager');
  await save.click();
  await expectSaved(drawer);
  await expect(drawer.getByText('Current', { exact: true })).toBeVisible();

  await chooseLead('Casey Lee', 'Head of Engineering');
  const handover = new Date(`${first.today}T00:00:00Z`);
  handover.setUTCDate(handover.getUTCDate() + 14);
  await drawer.getByLabel('First day', { exact: true }).fill(handover.toISOString().slice(0, 10));
  await page.screenshot({
    path: testInfo.outputPath('unit-lead-handover.png'),
    animations: 'disabled',
  });
  await save.click();
  await expectSaved(drawer);
  await expect(drawer.getByText('Scheduled', { exact: true })).toBeVisible();
  await expect(drawer.getByText('Head of Engineering', { exact: true })).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('unit-lead-schedule.png'),
    animations: 'disabled',
  });
  await drawer.getByRole('button', { name: 'Close', exact: true }).click();

  await page.reload();
  await expectScreen(page, organizationUrl, page.getByRole('heading', { name, exact: true }));
  await structure.click();
  await tree.click();
  const currentLead = outline.getByText('Riley Morgan · Department Manager', { exact: true });
  await expect(currentLead).toBeVisible();
  await expectAlignedStart(outline.getByRole('button', { name: /^(Finance|Consulting)$/ }), 2);
  await expectAlignedStart(currentLead.or(outline.getByText('Lead vacant', { exact: true })), 3);
  await page.screenshot({
    path: testInfo.outputPath('structure-tree.png'),
    animations: 'disabled',
  });
  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
  await expectAlignedStart(currentLead.or(engineering), 2);
  await page.screenshot({
    path: testInfo.outputPath('structure-tree-mobile.png'),
    animations: 'disabled',
  });

  await engineering.click();
  const successor = drawer.getByRole('listitem').filter({ hasText: 'Casey Lee' });
  await successor.getByRole('button', { name: 'Cancel assignment', exact: true }).click();
  await drawer.getByRole('button', { name: 'Cancel assignment', exact: true }).click();
  await expectSaved(drawer);
  await expect(successor.getByText('Cancelled', { exact: true })).toBeVisible();
  const incumbent = drawer.getByRole('listitem').filter({ hasText: 'Riley Morgan' });
  await expect(incumbent.getByText(/^From /)).toBeVisible();
});
