import type { components } from '../../../packages/api-client/src/generated/api';
import { organizationOrigin, personnelOrigin } from '../environment';
import { expect, test, type Locator, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen } from '../readiness';

type Schema = components['schemas'];

function moveDay(day: string, days: number) {
  const date = new Date(`${day}T00:00:00Z`);
  date.setUTCDate(date.getUTCDate() + days);
  return date.toISOString().slice(0, 10);
}

async function choose(page: Page, select: Locator, label: string) {
  await select.click();
  await chooseOption(select, page.getByRole('option', { name: label, exact: true }));
}

test('Personnel transfers a dated unit affiliation and Organization retires the old definition', async ({
  page: organizationPage,
}, testInfo) => {
  test.setTimeout(120_000);
  await organizationPage.goto(organizationOrigin);
  await register(organizationPage, `affiliations-${Date.now()}`);
  const name = 'Aster Studio';
  const slug = await createOrganization(organizationPage, name);
  const organizationUrl = organizationPage.url();
  const root = `/api/organizations/${slug}`;
  const sessionResponse = await organizationPage.request.get('/api/session');
  await expect(sessionResponse).toBeOK();
  const session: Schema['SessionResponse'] = await sessionResponse.json();
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };

  async function grant(permission: string) {
    await expect(
      await organizationPage.request.put(`${root}/business-grants/${session.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }
  await grant('organization.structure.manage');
  await grant('personnel.people.manage');
  let version: Schema['OrganizationStructureWorkspace']['version'] = 0;
  let today = '';
  for (const [definitionName, kind] of [
    ['Delivery', 'Department'],
    ['Platform', 'BusinessUnit'],
    ['North office', 'Location'],
  ] as const) {
    const response = await organizationPage.request.post(`${root}/structure/definitions`, {
      headers,
      data: { name: definitionName, kind, parentId: null, expectedVersion: version },
    });
    await expect(response).toBeOK();
    const structure: Schema['OrganizationStructureWorkspace'] = await response.json();
    version = structure.version;
    today = structure.today;
  }

  const personName = 'Riley Morgan';
  const draft = await organizationPage.request.post(`${root}/personnel/people`, {
    headers,
    data: { displayName: personName, contactEmail: null },
  });
  await expect(draft).toBeOK();
  const person: Schema['PersonDetail'] = await draft.json();
  await expect(
    await organizationPage.request.post(`${root}/personnel/people/${person.slug}/apply`, {
      headers,
      data: { expectedVersion: person.version },
    }),
  ).toBeOK();

  const personnelPage = await organizationPage.context().newPage();
  await personnelPage.setViewportSize({ width: 1440, height: 1000 });
  const personUrl = new URL(
    `/organizations/${slug}/people/${person.slug}?tab=affiliations`,
    personnelOrigin,
  ).href;
  const heading = personnelPage.getByRole('heading', { name: personName, exact: true });
  const tab = personnelPage.getByRole('tabpanel', { name: 'Affiliations', exact: true });
  const add = tab.getByRole('button', { name: 'Record affiliation', exact: true });
  await personnelPage.goto(personUrl);
  await expectScreen(personnelPage, personUrl, heading);
  await expect(tab.getByText('No affiliations recorded.', { exact: true })).toBeVisible();
  await expect(add).toHaveCount(0);
  await grant('personnel.people.manage-affiliations');

  await personnelPage.reload();
  await expectScreen(personnelPage, personUrl, heading);
  const editor = personnelPage.getByRole('dialog', { name: 'Record affiliation', exact: true });
  const save = editor.getByRole('button', { name: 'Save affiliation', exact: true });
  async function prepare(label: string, firstDay: string, location = false) {
    await add.click();
    if (location)
      await choose(
        personnelPage,
        editor.getByRole('combobox', { name: 'Type', exact: true }),
        'Work location',
      );

    await choose(
      personnelPage,
      editor.getByRole('combobox', {
        name: location ? 'Work location' : 'Organizational unit',
        exact: true,
      }),
      label,
    );
    await editor.getByLabel('First day', { exact: true }).fill(firstDay);
  }

  await prepare('Delivery (Department)', moveDay(today, -30));
  await save.click();
  await expectSaved(tab);
  await prepare('North office', moveDay(today, -24), true);
  await save.click();
  await expectSaved(tab);

  await prepare('Platform (Business unit)', moveDay(today, 14));
  await expect(
    editor.getByText('The affiliation with Delivery will end the day before this one starts.', {
      exact: true,
    }),
  ).toBeVisible();
  await personnelPage.screenshot({
    path: testInfo.outputPath('affiliation-transfer.png'),
    animations: 'disabled',
  });
  await save.click();
  await expectSaved(tab);
  const timeline = tab.getByRole('table', { name: 'Affiliations', exact: true });
  const platform = timeline.getByRole('row', { name: /Platform.*Scheduled/ });
  await expect(platform).toBeVisible();
  await expect(timeline.getByRole('row', { name: /North office.*Open.*Current/ })).toBeVisible();
  await personnelPage.screenshot({
    path: testInfo.outputPath('affiliations-timeline.png'),
    animations: 'disabled',
  });

  await organizationPage.reload();
  await expectScreen(
    organizationPage,
    organizationUrl,
    organizationPage.getByRole('heading', { name, exact: true }),
  );
  await organizationPage.getByRole('tab', { name: 'Structure', exact: true }).click();
  const units = organizationPage.getByRole('table', { name: 'Organizational units', exact: true });
  async function confirmArchive(unitName: string) {
    await units.getByRole('button', { name: unitName, exact: true }).click();
    const dialog = organizationPage.getByRole('dialog', { name: unitName, exact: true });
    await dialog.getByRole('button', { name: 'Archive', exact: true }).click();
    const confirmation = organizationPage.getByRole('alertdialog', {
      name: `Archive ${unitName}?`,
      exact: true,
    });
    await confirmation.getByRole('button', { name: 'Archive', exact: true }).click();
    return { confirmation, dialog };
  }

  const { confirmation, dialog } = await confirmArchive('Platform');
  await expect(confirmation.getByRole('alert')).toContainText('resolve scheduled ones');
  await confirmation.getByRole('button', { name: 'Cancel', exact: true }).click();
  await dialog.getByRole('button', { name: 'Close', exact: true }).click();

  await platform.getByRole('button', { name: 'Cancel affiliation', exact: true }).click();
  await personnelPage
    .getByRole('dialog', { name: 'Cancel affiliation', exact: true })
    .getByRole('button', { name: 'Cancel affiliation', exact: true })
    .click();
  await expectSaved(tab);
  await expect(timeline.getByRole('row', { name: /Delivery.*Open.*Current/ })).toBeVisible();
  await prepare('Platform (Business unit)', today);
  await save.click();
  await expectSaved(tab);
  await confirmArchive('Delivery');
  await expect(units.getByRole('row', { name: /Delivery.*Archived/ })).toBeVisible();

  await personnelPage.reload();
  await expectScreen(personnelPage, personUrl, heading);
  await expect(timeline.getByRole('row').nth(1)).toContainText('Current');
  await expect(timeline.getByRole('row', { name: /Delivery.*Ended.*Archived/ })).toBeVisible();
  await personnelPage.screenshot({
    path: testInfo.outputPath('affiliations-archived-history.png'),
    animations: 'disabled',
  });
  await personnelPage.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(personnelPage);
  await personnelPage
    .getByRole('tab', { name: 'Affiliations', exact: true })
    .scrollIntoViewIfNeeded();
  await personnelPage.screenshot({
    path: testInfo.outputPath('affiliations-mobile.png'),
    animations: 'disabled',
  });

  await personnelPage.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(personnelPage.getByText('Affiliation cancelled', { exact: true })).toBeVisible();
});
