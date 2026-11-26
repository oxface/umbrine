import type { components } from '../../../packages/api-client/src/generated/api';
import { organizationOrigin, projectsOrigin } from '../environment';
import { expect, test } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen } from '../readiness';

type Schema = components['schemas'];

test('Projects transfers department ownership before Organization archives the department', async ({
  page: organizationPage,
}, testInfo) => {
  test.setTimeout(120_000);
  await organizationPage.goto(organizationOrigin);
  await register(organizationPage, `ownership-${Date.now()}`);
  const organizationName = 'Aster Studio';
  const slug = await createOrganization(organizationPage, organizationName);
  const organizationUrl = organizationPage.url();
  const root = `/api/organizations/${slug}`;
  const sessionResponse = await organizationPage.request.get('/api/session');
  await expect(sessionResponse).toBeOK();
  const session: Schema['SessionResponse'] = await sessionResponse.json();
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };

  for (const permission of ['organization.structure.manage', 'projects.catalogue.manage']) {
    await expect(
      await organizationPage.request.put(`${root}/business-grants/${session.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }

  let version: Schema['OrganizationStructureWorkspace']['version'] = 0;
  for (const name of ['Sales', 'Engineering']) {
    const response = await organizationPage.request.post(`${root}/structure/definitions`, {
      headers,
      data: { name, kind: 'Department', parentId: null, expectedVersion: version },
    });
    await expect(response).toBeOK();
    const structure: Schema['OrganizationStructureWorkspace'] = await response.json();
    version = structure.version;
  }

  const accountResponse = await organizationPage.request.post(
    `${root}/projects/customer-accounts`,
    {
      headers,
      data: { name: 'Northstar' },
    },
  );
  await expect(accountResponse).toBeOK();
  const customer: Schema['CustomerAccount'] = await accountResponse.json();
  const projectResponse = await organizationPage.request.post(`${root}/projects`, {
    headers,
    data: { name: 'Atlas', customerAccountId: customer.id },
  });
  await expect(projectResponse).toBeOK();
  const project: Schema['Project'] = await projectResponse.json();

  const projectsPage = await organizationPage.context().newPage();
  await projectsPage.setViewportSize({ width: 1440, height: 960 });
  const accountUrl = `${projectsOrigin}/organizations/${slug}/customer-accounts/${customer.id}`;
  const projectUrl = `${projectsOrigin}/organizations/${slug}/projects/${project.id}`;
  const accountOwner = projectsPage.getByRole('region', {
    name: 'Customer relationship owner',
    exact: true,
  });
  const deliveryOwner = projectsPage.getByRole('region', { name: 'Delivery owner', exact: true });
  const history = projectsPage.getByRole('region', { name: 'Ownership history', exact: true });
  const editor = projectsPage.getByRole('dialog', { name: 'Change owner', exact: true });

  async function selectOwner(owner: string) {
    const department = editor.getByRole('combobox', { name: 'Owning department', exact: true });
    await department.click();
    await chooseOption(department, projectsPage.getByRole('option', { name: owner, exact: true }));
  }

  async function saveOwner() {
    await editor.getByRole('button', { name: 'Save ownership', exact: true }).click();
    await expect(editor).toBeHidden();
  }

  await projectsPage.goto(accountUrl);
  await expectScreen(
    projectsPage,
    accountUrl,
    projectsPage.getByRole('heading', { name: 'Northstar' }),
  );
  await expect(
    projectsPage.getByRole('link', {
      name: 'Help with Customer accounts (opens in a new tab)',
      exact: true,
    }),
  ).toHaveAttribute('href', /\/projects\/setup#help-ownership$/);
  await expect(accountOwner.getByText('Organization', { exact: true })).toBeVisible();
  await accountOwner.getByRole('button', { name: 'Change owner', exact: true }).click();
  await selectOwner('Sales');
  await saveOwner();
  await expectSaved(accountOwner);
  await expect(accountOwner.getByText('Sales', { exact: true })).toBeVisible();
  await expect(history.getByText('Organization → Sales', { exact: true })).toBeVisible();
  await projectsPage.screenshot({
    path: testInfo.outputPath('account-ownership.png'),
    animations: 'disabled',
  });

  await projectsPage.goto(projectUrl);
  await expectScreen(
    projectsPage,
    projectUrl,
    projectsPage.getByRole('heading', { name: 'Atlas' }),
  );
  await expect(deliveryOwner.getByText('Organization', { exact: true })).toBeVisible();
  await deliveryOwner.getByRole('button', { name: 'Change owner', exact: true }).click();
  await selectOwner('Engineering');
  await projectsPage.screenshot({
    path: testInfo.outputPath('project-ownership-editor.png'),
    animations: 'disabled',
  });
  await saveOwner();
  await expectSaved(deliveryOwner);
  await expect(deliveryOwner.getByText('Engineering', { exact: true })).toBeVisible();
  await expect(history.getByText('Organization → Engineering', { exact: true })).toBeVisible();
  await projectsPage.screenshot({
    path: testInfo.outputPath('project-ownership.png'),
    animations: 'disabled',
  });

  await organizationPage.setViewportSize({ width: 1440, height: 960 });
  await organizationPage.reload();
  await expectScreen(
    organizationPage,
    organizationUrl,
    organizationPage.getByRole('heading', { name: organizationName, exact: true }),
  );
  await organizationPage.getByRole('tab', { name: 'Structure', exact: true }).click();
  const units = organizationPage.getByRole('table', { name: 'Organizational units', exact: true });
  const salesDetails = organizationPage.getByRole('dialog', { name: 'Sales', exact: true });
  const confirmation = organizationPage.getByRole('alertdialog', {
    name: 'Archive Sales?',
    exact: true,
  });
  async function confirmArchive() {
    await units.getByRole('button', { name: 'Sales', exact: true }).click();
    await salesDetails.getByRole('button', { name: 'Archive', exact: true }).click();
    await confirmation.getByRole('button', { name: 'Archive', exact: true }).click();
  }

  await confirmArchive();
  await expect(confirmation.getByRole('alert')).toContainText(
    'Reassign the customer accounts and projects',
  );
  await expect(confirmation.getByRole('listitem')).toHaveText(['Customer account · Northstar']);
  await organizationPage.screenshot({
    path: testInfo.outputPath('ownership-archive-guard.png'),
    animations: 'disabled',
  });
  await confirmation.getByRole('button', { name: 'Cancel', exact: true }).click();
  await salesDetails.getByRole('button', { name: 'Close', exact: true }).click();

  await projectsPage.getByRole('link', { name: 'Northstar', exact: true }).click();
  await expectScreen(
    projectsPage,
    accountUrl,
    projectsPage.getByRole('heading', { name: 'Northstar' }),
  );
  await expect(accountOwner.getByText('Sales', { exact: true })).toBeVisible();
  await accountOwner.getByRole('button', { name: 'Change owner', exact: true }).click();
  await selectOwner('Organization');
  await saveOwner();
  await expectSaved(accountOwner);
  await expect(history.getByText('Sales → Organization', { exact: true })).toBeVisible();
  await confirmArchive();
  await expect(units.getByRole('row', { name: /Sales.*Archived/ })).toBeVisible();

  await projectsPage.reload();
  await expectScreen(
    projectsPage,
    accountUrl,
    projectsPage.getByRole('heading', { name: 'Northstar' }),
  );
  await expect(history.getByText('Sales → Organization', { exact: true })).toBeVisible();
  await accountOwner.getByRole('button', { name: 'Change owner', exact: true }).click();
  const department = editor.getByRole('combobox', { name: 'Owning department', exact: true });
  await department.click();
  await expect(projectsPage.getByRole('option', { name: 'Sales', exact: true })).toHaveCount(0);
  await department.press('Escape');
  await editor.getByRole('button', { name: 'Close', exact: true }).click();
  await projectsPage.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(projectsPage);
  await projectsPage.screenshot({
    path: testInfo.outputPath('ownership-history-mobile.png'),
    animations: 'disabled',
  });
});
