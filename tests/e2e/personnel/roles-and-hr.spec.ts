import { expectSaved } from '../readiness';
import { createOrganization } from '../organizations';
import { personnelOrigin } from '../environment';
import { expect, test } from '../fixtures';
import { mkdir } from 'node:fs/promises';
import { register } from '../identity';

test('organization roles and separate responsible-HR assignment across both portals', async ({
  page,
  context,
}, testInfo) => {
  await mkdir('.artifacts/roles-and-hr', { recursive: true });
  const stamp = Date.now();
  const username = `hr-owner-${stamp}`;
  const memberName = `Foundation ${username}`;
  const organizationName = `Responsibility ${stamp}`;
  await page.goto('/');
  await register(page, username);
  const slug = await createOrganization(page, organizationName);
  await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
  await expect(page.getByRole('tab', { name: 'Roles', exact: true })).toHaveAttribute(
    'aria-selected',
    'true',
  );
  await page.getByRole('tab', { name: 'Direct grants', exact: true }).click();
  await expect(page.getByRole('group', { name: 'People profiles', exact: true })).toBeVisible();
  await expect(
    page.getByRole('group', { name: 'Questions and exercises', exact: true }),
  ).toBeVisible();
  const directGrants = page.getByRole('region', { name: 'Business permissions', exact: true });
  await expect(directGrants.getByRole('region', { name: 'Personnel', exact: true })).toBeVisible();
  await expect(directGrants.getByRole('region', { name: 'Hiring', exact: true })).toBeVisible();
  await page.setViewportSize({ width: 320, height: 740 });
  await expect
    .poll(async () => {
      const primary = await page.getByTestId('topbar-primary').boundingBox();
      const account = await page.getByTestId('topbar-account').boundingBox();
      return !!primary && !!account && primary.x + primary.width <= account.x;
    })
    .toBe(true);
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.screenshot({
    path: '.artifacts/roles-and-hr/direct-grants-mobile.png',
    fullPage: true,
  });
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.screenshot({
    path: '.artifacts/roles-and-hr/direct-grants-desktop.png',
    fullPage: true,
  });
  await page.getByRole('tab', { name: 'Roles', exact: true }).click();
  await page.getByRole('button', { name: 'New role', exact: true }).click();
  const editor = page.getByRole('dialog', { name: 'New role', exact: true });
  await editor.getByLabel('Role name', { exact: true }).fill('People coordinator');
  await editor
    .getByRole('checkbox', { name: 'Manage people (includes viewing)', exact: true })
    .check();
  await editor.getByRole('checkbox', { name: 'Assign responsible HR', exact: true }).check();
  for (const permission of [
    'View Growth framework',
    'Prepare assigned employee performance reviews',
    'View Hiring openings',
    'Manage customer accounts and projects',
    'Manage project assignments and teams',
  ]) {
    await editor.getByRole('checkbox', { name: permission, exact: true }).check();
  }
  await expect.poll(async () => (await editor.boundingBox())?.width ?? 0).toBeGreaterThan(820);
  await editor.evaluate((dialog) => {
    const contents = dialog.querySelector('.overflow-y-auto');
    if (contents) contents.scrollTop = 0;
  });
  await page.screenshot({
    path: testInfo.outputPath('permission-editor-wide.png'),
    animations: 'disabled',
  });
  await editor.getByRole('button', { name: 'Close', exact: true }).click();
  const unsaved = page.getByRole('alertdialog');
  await expect(unsaved).toBeVisible();
  await unsaved.getByRole('button', { name: 'Stay on this page', exact: true }).click();
  await expect(editor.getByLabel('Role name', { exact: true })).toHaveValue('People coordinator');
  await page.setViewportSize({ width: 320, height: 740 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.screenshot({ path: '.artifacts/roles-and-hr/role-editor-mobile.png' });
  await editor.getByRole('button', { name: 'Save role', exact: true }).click();
  await expect(editor).toHaveCount(0);
  await page.setViewportSize({ width: 1280, height: 900 });
  const details = page.getByRole('region', { name: 'Role details', exact: true });
  await expect(
    details.getByRole('heading', { name: 'People coordinator', exact: true }),
  ).toBeVisible();
  const growth = details.getByRole('region', { name: 'Growth', exact: true });
  await expect(
    growth.getByRole('heading', { name: 'Performance reviews', exact: true }),
  ).toBeVisible();
  const projects = details.getByRole('region', { name: 'Projects', exact: true });
  await expect(
    projects.getByText('Manage project assignments and teams', { exact: true }),
  ).toBeVisible();
  await page.screenshot({ path: testInfo.outputPath('permission-overview.png'), fullPage: true });
  const member = details.getByRole('combobox', { name: 'Organization member', exact: true });
  const assignRole = details.getByRole('button', { name: 'Assign role', exact: true });
  await expect
    .poll(async () => {
      const input = await member.boundingBox();
      const button = await assignRole.boundingBox();
      return input && button
        ? Math.abs(input.y + input.height / 2 - (button.y + button.height / 2))
        : Infinity;
    })
    .toBeLessThanOrEqual(1);
  await member.fill(username);
  await page.getByRole('option', { name: new RegExp(username) }).click();
  await details.getByRole('button', { name: 'Assign role', exact: true }).click();
  await expect(details.getByRole('status')).toContainText('Role membership updated.');
  await page.screenshot({ path: '.artifacts/roles-and-hr/role-desktop.png', fullPage: true });

  const personnel = await context.newPage();
  await personnel.goto(`${personnelOrigin}/organizations/${slug}/people`);
  await personnel.getByRole('button', { name: 'New person draft', exact: true }).click();
  await personnel.getByLabel('Display name', { exact: true }).fill('Riley Responsibility');
  await expectSaved(personnel);
  await personnel.getByRole('button', { name: 'Apply profile', exact: true }).click();
  await expect(
    personnel.getByRole('heading', { name: 'Riley Responsibility', exact: true }),
  ).toBeVisible();
  const personUrl = personnel.url();
  await personnel.getByRole('tab', { name: 'Responsible HR', exact: true }).click();
  const hr = personnel.getByRole('region', { name: 'Responsible HR', exact: true });
  await hr.getByRole('button', { name: 'Assign responsible HR', exact: true }).click();
  const assignment = personnel.getByRole('dialog', { name: 'Assign responsible HR', exact: true });
  await expect
    .poll(async () => {
      const input = await assignment
        .getByRole('combobox', { name: 'Responsible HR member', exact: true })
        .boundingBox();
      const button = await assignment
        .getByRole('button', { name: 'Assign responsible HR', exact: true })
        .boundingBox();
      return input && button
        ? Math.abs(input.y + input.height / 2 - (button.y + button.height / 2))
        : Infinity;
    })
    .toBeLessThanOrEqual(1);
  await assignment
    .getByRole('combobox', { name: 'Responsible HR member', exact: true })
    .fill(username);
  await personnel.getByRole('option', { name: new RegExp(username) }).click();
  await assignment.getByRole('button', { name: 'Assign responsible HR', exact: true }).click();
  await expect(hr.getByRole('status')).toContainText('HR responsibility updated.');
  await expect(
    hr.getByRole('button', { name: `Remove ${memberName} as responsible HR`, exact: true }),
  ).toBeEnabled();
  await personnel.setViewportSize({ width: 320, height: 740 });
  expect(await personnel.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await personnel.screenshot({
    path: '.artifacts/roles-and-hr/responsibility-mobile.png',
    fullPage: true,
  });
  await hr
    .getByRole('button', { name: `Remove ${memberName} as responsible HR`, exact: true })
    .click();
  await expect(hr.getByText('No responsible HR assigned.', { exact: true })).toBeVisible();
  await personnel.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(personnel.getByText('Responsible HR assigned', { exact: true })).toBeVisible();
  await expect(personnel.getByText('Responsible HR removed', { exact: true })).toBeVisible();
  await personnel.close();

  await details.getByRole('button', { name: 'Edit role', exact: true }).click();
  const edit = page.getByRole('dialog', { name: 'Edit role', exact: true });
  await edit
    .getByRole('checkbox', { name: 'Manage people (includes viewing)', exact: true })
    .uncheck();
  await edit.getByRole('checkbox', { name: 'View people', exact: true }).check();
  await edit.getByRole('button', { name: 'Save role', exact: true }).click();
  await expect(edit).toHaveCount(0);
  const readOnly = await context.newPage();
  await readOnly.goto(personUrl);
  await expect(readOnly.getByLabel('Display name', { exact: true })).toBeDisabled();
  await expect(readOnly.getByRole('button', { name: 'Apply profile', exact: true })).toHaveCount(0);
  // Responsible-HR assignment remains separately authorized even without profile editing.
  await readOnly.getByRole('tab', { name: 'Responsible HR', exact: true }).click();
  await readOnly.getByRole('button', { name: 'Assign responsible HR', exact: true }).click();
  await expect(
    readOnly.getByRole('combobox', { name: 'Responsible HR member', exact: true }),
  ).toBeEnabled();
  await details
    .getByRole('button', { name: `Remove ${memberName} from role`, exact: true })
    .click();
  await expect(details.getByText('No members assigned.', { exact: true })).toBeVisible();
  await readOnly.reload();
  await expect(readOnly.getByRole('alert')).toContainText('do not have access');
  await readOnly.close();
  await page.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(page.getByText('Business role created', { exact: true })).toBeVisible();
  await expect(page.getByText('Business role changed', { exact: true })).toBeVisible();
  await expect(page.getByText('Role membership changed', { exact: true })).toHaveCount(2);
});
