import { personnelOrigin } from '../environment';
import { expect, test, type Page } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { register } from '../identity';

async function organization(page: Page, prefix: string) {
  const stamp = Date.now();
  await page.goto('/');
  await register(page, `${prefix}-${stamp}`);
  await page.getByLabel('Organization name', { exact: true }).fill(`${prefix} ${stamp}`);
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: `${prefix} ${stamp}`, exact: true }),
  ).toBeVisible();
  const slug = new URL(page.url()).pathname.split('/').at(-1)!;
  const session = await (await page.request.get('/api/session')).json();
  return { slug, session };
}

test('global unsaved-change decisions protect organization edits and persist them across tabs', async ({
  page,
}) => {
  await organization(page, 'guard');
  const name = page.getByLabel('Organization name', { exact: true });
  await name.fill('Unfinished organization edit');
  await expect(page.getByRole('status', { name: 'Activity', exact: true })).toHaveAttribute(
    'data-state',
    'unsaved',
  );
  await page.getByRole('tab', { name: 'Membership', exact: true }).click();
  await page.getByRole('tab', { name: 'General', exact: true }).click();
  await expect(name).toHaveValue('Unfinished organization edit');
  await page.getByRole('link', { name: 'Your organizations', exact: false }).click();
  const confirmation = page.getByRole('alertdialog');
  await expect(confirmation).toHaveCount(1);
  await confirmation.getByRole('button', { name: 'Stay on this page', exact: true }).click();
  await expect(name).toHaveValue('Unfinished organization edit');
  await page.getByRole('link', { name: 'Your organizations', exact: false }).click();
  await confirmation.getByRole('button', { name: 'Leave page', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: 'Your organizations', exact: true }),
  ).toBeVisible();
});

test('shared error fallback handles unowned request failures and render failures without raw diagnostics', async ({
  page,
  context,
}) => {
  const { slug, session } = await organization(page, 'feedback');
  const root = `/api/organizations/${slug}`;
  expect(
    (
      await page.request.put(`${root}/business-grants/${session.user.id}`, {
        headers: { 'X-CSRF-TOKEN': session.csrfToken },
        data: { permission: 'personnel.people.manage', isGranted: true, expectedVersion: 0 },
      })
    ).ok(),
  ).toBe(true);
  const created = await page.request.post(`${root}/personnel/people`, {
    headers: { 'X-CSRF-TOKEN': session.csrfToken },
    data: { displayName: 'Feedback person', contactEmail: null },
  });
  expect(created.ok()).toBe(true);
  const person = await created.json();
  const personnel = await context.newPage();
  await personnel.route('**/permissions', (route) =>
    route.fulfill({
      status: 500,
      contentType: 'application/problem+json',
      body: JSON.stringify({ type: 'urn:umbrine:problem:operation.failed' }),
    }),
  );
  await personnel.goto(`${personnelOrigin}/organizations/${slug}/people/${person.slug}`);
  await expect(
    personnel
      .getByRole('region', { name: 'Notifications', exact: true })
      .getByRole('heading', { name: 'Request failed', exact: true }),
  ).toBeVisible();
  await mkdir('.artifacts/shared-feedback', { recursive: true });
  await personnel.setViewportSize({ width: 320, height: 740 });
  expect(await personnel.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await personnel.screenshot({ path: '.artifacts/shared-feedback/request-error-mobile.png' });
  await personnel.setViewportSize({ width: 1280, height: 900 });
  await personnel.getByRole('region', { name: 'Notifications', exact: true }).hover();
  await personnel.getByRole('button', { name: 'Dismiss notification', exact: true }).click();
  await expect(
    personnel
      .getByRole('region', { name: 'Notifications', exact: true })
      .getByRole('heading', { name: 'Request failed', exact: true }),
  ).toHaveCount(0);
  await personnel.unroute('**/permissions');
  await personnel.reload();
  await personnel.getByLabel('Contact email (optional)', { exact: true }).fill('not an email');
  await expect(personnel.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
  await personnel.getByRole('button', { name: 'Apply profile', exact: true }).click();
  await expect(personnel.getByRole('alert')).toContainText('valid contact email');
  await expect(
    personnel
      .getByRole('region', { name: 'Notifications', exact: true })
      .getByRole('heading', { name: 'Request failed', exact: true }),
  ).toHaveCount(0);
  await personnel.route(`**${root}/personnel/people`, (route) =>
    route.fulfill({ json: { invalid: 'not a list' } }),
  );
  await personnel.goto(`${personnelOrigin}/organizations/${slug}/people`);
  await expect(
    personnel.getByRole('heading', { name: 'Something went wrong', exact: true }),
  ).toBeVisible();
  await expect(personnel.getByRole('alert')).not.toContainText('TypeError');
  await personnel.unroute(`**${root}/personnel/people`);
  await personnel.getByRole('button', { name: 'Reload page', exact: true }).click();
  await expect(personnel.getByRole('heading', { name: 'People', exact: true })).toBeVisible();
});

test('direct grants display shell saving and saved feedback', async ({ page }) => {
  await organization(page, 'saving');
  await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
  await page.getByRole('tab', { name: 'Direct grants', exact: true }).click();
  await page.route('**/business-grants/*', async (route) => {
    if (route.request().method() === 'PUT')
      await new Promise((resolve) => setTimeout(resolve, 700));
    await route.continue();
  });
  const grant = page.getByRole('checkbox', { name: /^View people for/ });
  await grant.check();
  const activity = page.getByRole('status', { name: 'Activity', exact: true });
  await expect(activity).toHaveAttribute('data-state', 'saving');
  await expect(activity).toContainText('Saving…');
  await expect(activity).toContainText('Changes saved');
  await expect(grant).toBeChecked();
});
