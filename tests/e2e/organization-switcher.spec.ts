import { personnelOrigin } from './environment';
import { expect, test } from '@playwright/test';
import { register } from './identity';

test('each portal selects a sole organization and switches organization without carrying record context', async ({
  page,
}) => {
  const stamp = Date.now();
  const first = `Maple ${stamp}`;
  const second = `Willow ${stamp}`;
  await page.goto('/');
  await register(page, `org-switcher-${stamp}`);

  async function create(name: string) {
    await page.getByLabel('Organization name', { exact: true }).fill(name);
    await page.getByRole('button', { name: 'Create organization', exact: true }).click();
    await expect(page.getByRole('heading', { name, exact: true })).toBeVisible();
    const slug = new URL(page.url()).pathname.split('/').at(-1)!;
    await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
    await page.getByRole('tab', { name: 'Direct grants', exact: true }).click();
    const manage = page.getByRole('checkbox', { name: /^Manage people/ });
    await manage.check();
    await expect(manage).toBeEnabled();
    return slug;
  }

  async function switchOrganization(name: string) {
    await page.getByRole('combobox', { name: 'Switch organization', exact: true }).fill(name);
    await page.getByRole('option', { name, exact: true }).click();
  }

  async function switchApp(name: string) {
    await page.getByRole('button', { name: 'Apps', exact: true }).click();
    await page.getByRole('menuitem', { name, exact: true }).click();
  }

  const firstSlug = await create(first);
  await page.goto('/');
  await expect(page).toHaveURL(new RegExp(`/organizations/${firstSlug}$`));
  await page.goto(personnelOrigin);
  await expect(page).toHaveURL(new RegExp(`/organizations/${firstSlug}/people$`));
  await expect(
    page.getByRole('combobox', { name: 'Switch organization', exact: true }),
  ).toHaveValue(first);
  await switchApp('Organization');
  await page.getByRole('combobox', { name: 'Switch organization', exact: true }).click();
  await page.getByRole('button', { name: 'Manage organizations', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: 'Your organizations', exact: true }),
  ).toBeVisible();
  const secondSlug = await create(second);
  await switchOrganization(first);
  await expect(page).toHaveURL(new RegExp(`/organizations/${firstSlug}$`));
  await expect(page.getByRole('heading', { name: first, exact: true })).toBeVisible();
  await switchApp('Personnel');
  await page.getByRole('button', { name: 'New person draft', exact: true }).click();
  await page.getByLabel('Display name', { exact: true }).fill('Maple person');
  await expect(page.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
  await switchOrganization(second);
  await expect(page).toHaveURL(new RegExp(`/organizations/${secondSlug}/people$`));
  await expect(page.getByText('No people recorded yet.', { exact: true })).toBeVisible();
  await expect(page.getByText('Maple person', { exact: true })).toHaveCount(0);
  await page.setViewportSize({ width: 320, height: 740 });
  await switchOrganization(first);
  await expect(page).toHaveURL(new RegExp(`/organizations/${firstSlug}/people$`));
  await expect(page.getByRole('link', { name: 'Maple person', exact: true })).toBeVisible();
  await expect(
    page.getByRole('combobox', { name: 'Switch organization', exact: true }),
  ).toHaveValue(first);
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await switchApp('Organization');
  await expect(page).toHaveURL(new RegExp(`/organizations/${firstSlug}$`));
});
