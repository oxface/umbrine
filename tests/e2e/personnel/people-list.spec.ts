import { personnelOrigin } from '../environment';
import { expect, test, type Locator } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { register } from '../identity';

test('People collection filters the full result set, persists layout, and works as mobile cards', async ({
  page,
}) => {
  test.setTimeout(60_000);
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto('/');
  await register(page, `people-list-${Date.now()}`);
  await page.getByLabel('Organization name', { exact: true }).fill('People Collection Studio');
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: 'People Collection Studio', exact: true }),
  ).toBeVisible();
  const slug = new URL(page.url()).pathname.split('/').at(-1)!;
  await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
  await page.getByRole('tab', { name: 'Direct grants', exact: true }).click();
  const manage = page.getByRole('checkbox', { name: /^Manage people/ });
  await manage.check();
  await expect(manage).toBeEnabled();
  const { csrfToken, user } = await (await page.request.get('/api/session')).json();
  const organizations = await (await page.request.get('/api/organizations')).json();
  const organization = organizations.find((item: { slug: string }) => item.slug === slug);
  expect(organization).toBeDefined();
  const preferencesKey = `umbrine:collection:people:v1:${user.id}:${organization.id}`;
  const path = `/api/organizations/${slug}/personnel/people`;
  let first: { slug: string; version: number } | undefined;

  // Set up actual E2E records with mixed lifecycle states, not a mocked list response.
  for (let index = 1; index <= 12; index++) {
    const response = await page.request.post(path, {
      headers: { 'X-CSRF-TOKEN': csrfToken },
      data: { displayName: `Person ${String(index).padStart(2, '0')}`, contactEmail: null },
    });
    expect(response.ok()).toBe(true);
    const person = await response.json();
    if (index % 2 === 1) {
      const applied = await page.request.post(`${path}/${person.slug}/apply`, {
        headers: { 'X-CSRF-TOKEN': csrfToken },
        data: { expectedVersion: person.version },
      });
      expect(applied.ok()).toBe(true);
      if (index === 1) first = await applied.json();
    }
  }

  const url = `${personnelOrigin}/organizations/${slug}/people`;
  // Exercise people arriving before the organization directory, rather than relying on CI timing.
  await page.route(
    `${personnelOrigin}/api/organizations`,
    async (route) => {
      const response = await route.fetch();
      await new Promise((resolve) => setTimeout(resolve, 1000));
      await route.fulfill({ response });
    },
    { times: 1 },
  );
  await page.goto(url);
  const collection = page.getByRole('region', { name: 'People collection', exact: true });
  const table = page.getByRole('table', { name: 'People', exact: true });
  await expect(table.getByRole('row')).toHaveCount(13);
  await expect
    .poll(() =>
      page.evaluate(() =>
        Object.keys(localStorage).filter((key) => key.startsWith('umbrine:collection:people:v1:')),
      ),
    )
    .toEqual([preferencesKey]);
  async function choose(label: string, option: string, container: Locator = collection) {
    await container.getByRole('combobox', { name: label, exact: true }).click();
    await page.getByRole('option', { name: option, exact: true }).click();
  }
  await choose('Rows per page', '10');
  await expect(table.getByRole('row')).toHaveCount(11);
  await collection.getByRole('button', { name: 'Next', exact: true }).click();
  await expect(collection.getByText('11–12 of 12', { exact: true })).toBeVisible();
  await collection.getByRole('textbox', { name: 'Search people', exact: true }).fill('Person 01');
  await expect(collection.getByText('1–1 of 1', { exact: true })).toBeVisible();
  await collection.getByRole('button', { name: 'Clear name search', exact: true }).click();
  await collection.getByRole('button', { name: 'Person', exact: true }).click();
  await expect(table.getByRole('columnheader', { name: 'Person', exact: true })).toHaveAttribute(
    'aria-sort',
    'descending',
  );
  await expect(table.getByRole('row').nth(1)).toContainText('Person 12');
  await collection.getByRole('button', { name: 'Draft changes', exact: true }).click();
  await collection.getByRole('button', { name: 'Columns', exact: true }).click();
  let dialog = page.getByRole('dialog', { name: 'Columns', exact: true });
  await expect(dialog.getByRole('checkbox', { name: 'Show Person', exact: true })).toBeDisabled();
  await dialog.getByRole('checkbox', { name: 'Show Draft changes', exact: true }).uncheck();
  await dialog.getByRole('button', { name: 'Move Profile state up', exact: true }).click();
  await dialog.getByRole('button', { name: 'Done', exact: true }).click();
  await expect(table.getByRole('columnheader', { name: 'Person', exact: true })).toHaveAttribute(
    'aria-sort',
    'ascending',
  );
  await page.reload();
  await expect(table.getByRole('columnheader')).toHaveText(['Profile state', 'Person']);
  await expect(
    collection.getByRole('combobox', { name: 'Rows per page', exact: true }),
  ).toHaveValue('10');

  const changed = await page.request.put(`${path}/${first!.slug}/draft`, {
    headers: { 'X-CSRF-TOKEN': csrfToken },
    data: {
      expectedVersion: first!.version,
      profile: { displayName: 'Person 01', contactEmail: 'updated@example.test' },
    },
  });
  expect(changed.ok()).toBe(true);
  await page.reload();
  await collection.getByRole('button', { name: 'Filters', exact: true }).click();
  dialog = page.getByRole('dialog', { name: 'Filters', exact: true });
  await choose('Profile state', 'Registered', dialog);
  await choose('Draft changes', 'Changes pending', dialog);
  await dialog.getByRole('checkbox', { name: 'Keep Profile state visible', exact: true }).uncheck();
  await dialog.getByRole('button', { name: 'Done', exact: true }).click();
  await expect(table.getByRole('row')).toHaveCount(2);
  await expect(table.getByRole('row').nth(1)).toContainText('Person 01');
  await expect(
    collection.getByRole('combobox', { name: 'Profile state', exact: true }),
  ).toHaveCount(0);
  await expect(
    collection.getByRole('button', { name: 'Clear profile state filter', exact: true }),
  ).toBeVisible();
  await page.reload();
  await expect(table.getByRole('row')).toHaveCount(2);
  await collection
    .getByRole('textbox', { name: 'Search people', exact: true })
    .fill('No matching name');
  await expect(
    collection.getByText('No people match these filters.', { exact: true }),
  ).toBeVisible();
  await collection.getByRole('button', { name: 'Clear filters', exact: true }).click();
  await expect(table.getByRole('row')).toHaveCount(11);
  await mkdir('.artifacts/people-list', { recursive: true });
  await page.screenshot({ path: '.artifacts/people-list/desktop.png', animations: 'disabled' });

  await page.setViewportSize({ width: 390, height: 844 });
  await expect(table).toHaveCount(0);
  await expect(collection.getByRole('article')).toHaveCount(10);
  await choose('Sort people', 'Person · Z–A');
  await expect(collection.getByRole('article').first()).toContainText('Person 12');
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.screenshot({ path: '.artifacts/people-list/mobile.png', animations: 'disabled' });
  await collection.getByRole('button', { name: 'Columns', exact: true }).click();
  dialog = page.getByRole('dialog', { name: 'Columns', exact: true });
  await expect
    .poll(async () => {
      const box = await dialog.boundingBox();
      return box && Math.round(box.y + box.height);
    })
    .toBe(844);
  await expect(dialog.getByRole('checkbox', { name: 'Show Person', exact: true })).toBeDisabled();
  await page.screenshot({
    path: '.artifacts/people-list/mobile-columns.png',
    animations: 'disabled',
  });
  await page.keyboard.press('Escape');
  await expect(dialog).toHaveCount(0);
  await expect(collection.getByRole('button', { name: 'Columns', exact: true })).toBeFocused();
  await page.setViewportSize({ width: 320, height: 740 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  // Mobile cards open from their background as well as their native name link.
  await collection
    .getByRole('article', { name: 'Person 12', exact: true })
    .locator('dd')
    .last()
    .click();
  await expect(page.getByLabel('Display name', { exact: true })).toHaveValue('Person 12');
  await page.goBack();
  await expect(collection.getByRole('article').first()).toContainText('Person 12');

  // Corrupt storage restores usable defaults rather than hiding the identifier or crashing.
  await page.evaluate((key) => localStorage.setItem(key, '{broken'), preferencesKey);
  await page.reload();
  await expect(collection.getByRole('article')).toHaveCount(12);
  await expect(collection.getByRole('article').first()).toContainText('Person 01');
  await page.addInitScript(() => {
    Storage.prototype.getItem = () => {
      throw new Error('Storage disabled');
    };
    Storage.prototype.setItem = () => {
      throw new Error('Storage disabled');
    };
  });
  await page.reload();
  await choose('Sort people', 'Person · Z–A');
  await expect(collection.getByRole('article').first()).toContainText('Person 12');
  expect(errors).toEqual([]);
});
