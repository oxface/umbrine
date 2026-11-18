import { expectAddress, openPopup } from '../readiness';
import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { resolve } from 'node:path';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';

test('record tabs, shared history, app discovery and compact mobile account controls', async ({
  page,
}) => {
  const screenshots = resolve('.artifacts/ui-review');
  await mkdir(screenshots, { recursive: true });
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));
  const screenshot = async (name: string) => {
    await page.evaluate(async () => {
      await document.fonts.ready;
      window.scrollTo(0, 0);
      await new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)));
    });
    await page.screenshot({
      path: resolve(screenshots, `${name}.png`),
      fullPage: true,
      animations: 'disabled',
    });
  };
  const fits = () => expectNoHorizontalOverflow(page);
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto('/');
  await register(page, `ui-review-${Date.now()}`);
  await page.getByLabel('Organization name', { exact: true }).fill('Aster Studio');
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Aster Studio', exact: true })).toBeVisible();
  await expect(page.getByRole('tab', { name: 'General', exact: true })).toHaveAttribute(
    'aria-selected',
    'true',
  );
  const tabsBox = await page.getByRole('tablist', { name: 'Organization sections' }).boundingBox();
  expect(tabsBox!.height).toBeLessThan(80);
  const panelBox = await page.getByRole('tabpanel', { name: 'General', exact: true }).boundingBox();
  expect(panelBox!.y).toBeGreaterThan(tabsBox!.y);
  await screenshot('organization-general-desktop');
  await page.getByRole('tab', { name: 'General', exact: true }).focus();
  await page.keyboard.press('ArrowRight');
  await expect(page.getByRole('tab', { name: 'Membership', exact: true })).toBeFocused();
  await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
  await page.getByRole('tab', { name: 'Direct grants', exact: true }).click();
  const manage = page.getByRole('checkbox', { name: /^Manage people/ });
  await manage.check();
  await expect(manage).toBeEnabled();
  await page.setViewportSize({ width: 390, height: 844 });
  await fits();
  await screenshot('organization-permissions-mobile');
  await openPopup(
    page.getByRole('button', { name: 'Account menu', exact: true, includeHidden: true }),
    page.getByRole('menu'),
  );
  await expect(page.getByRole('menuitem', { name: 'Sign out', exact: true })).toBeVisible();
  await screenshot('account-menu-mobile');
  await page.keyboard.press('Escape');
  await expect(page.getByRole('menu')).toHaveCount(0);
  await page.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(page.getByRole('region', { name: 'Organization history' })).toBeVisible();
  await expect(page.getByText('Business permission changed', { exact: true })).toBeVisible();
  await screenshot('organization-history-mobile');
  await openPopup(
    page.getByRole('button', { name: 'Apps', exact: true, includeHidden: true }),
    page.getByRole('menu'),
  );
  await page.getByRole('menuitem', { name: 'Personnel', exact: true }).click();
  await page.getByRole('button', { name: 'New person draft', exact: true }).click();
  await page.getByLabel('Display name', { exact: true }).fill('Riley Example');
  await page.getByLabel('Contact email (optional)', { exact: true }).fill('riley@example.test');
  await expect(page.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
  await page.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(page.getByRole('region', { name: 'Person history', exact: true })).toBeVisible();
  await page.getByRole('tab', { name: 'Profile', exact: true }).click();
  await expect(page.getByLabel('Display name', { exact: true })).toHaveValue('Riley Example');
  await fits();
  await screenshot('person-profile-mobile');
  await page.setViewportSize({ width: 320, height: 740 });
  await fits();
  await openPopup(
    page.getByRole('button', { name: 'Account menu', exact: true, includeHidden: true }),
    page.getByRole('menu'),
  );
  await expect(page.getByRole('menuitem', { name: 'Sign out', exact: true })).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('menu')).toHaveCount(0);
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.getByRole('button', { name: 'Apply profile', exact: true }).click();
  await expect(page.getByRole('region', { name: 'Recorded profile', exact: true })).toContainText(
    'Riley Example',
  );
  await screenshot('person-profile-desktop');
  await page.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(
    page
      .getByRole('region', { name: 'Person history', exact: true })
      .getByRole('heading', { name: 'Profile applied', exact: true }),
  ).toBeVisible();
  await screenshot('person-history-desktop');
  // A failed autosave must keep SPA navigation guarded by the shared alert dialog.
  await page.getByRole('tab', { name: 'Profile', exact: true }).click();
  await page.route('**/api/organizations/**/personnel/people/*/draft', (route) =>
    route.fulfill({ status: 503, json: { type: 'urn:umbrine:problem:operation.failed' } }),
  );
  await page.getByLabel('Display name', { exact: true }).fill('Unsaved local edit');
  await expect(page.getByRole('status').filter({ hasText: 'Draft not saved' })).toBeVisible();
  const editorUrl = page.url();
  const people = page.getByRole('link', { name: '← People', exact: true });
  await people.click();
  const confirmation = page.getByRole('alertdialog', { name: 'Leave with unsaved changes?' });
  const stay = confirmation.getByRole('button', { name: 'Stay on this page', exact: true });
  await expect(stay).toBeFocused();
  await page.setViewportSize({ width: 320, height: 740 });
  const bounds = await confirmation.boundingBox();
  expect(bounds!.x).toBeGreaterThanOrEqual(0);
  expect(bounds!.x + bounds!.width).toBeLessThanOrEqual(320);
  await screenshot('unsaved-changes-mobile');
  await stay.click();
  await expect(confirmation).toHaveCount(0);
  await expect(people).toBeFocused();
  await expectAddress(page, editorUrl);
  await expect(page.getByLabel('Display name', { exact: true })).toHaveValue('Unsaved local edit');
  await people.click();
  await expect(confirmation).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(confirmation).toHaveCount(0);
  await expectAddress(page, editorUrl);
  await people.click();
  await confirmation.getByRole('button', { name: 'Leave page', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'People', exact: true })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Riley Example', exact: true })).toBeVisible();
  expect(errors).toEqual([]);
});
