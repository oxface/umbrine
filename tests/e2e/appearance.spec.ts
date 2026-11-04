import { expect, test } from '@playwright/test';
import { hiringOrigin, personnelOrigin, operatorOrigin } from './environment';
import { mkdir } from 'node:fs/promises';

test('appearance follows system, persists explicit choices across portals and keeps footer below content', async ({
  page,
}) => {
  await mkdir('.artifacts/appearance', { recursive: true });
  await page.emulateMedia({ colorScheme: 'dark' });
  await page.goto('/');
  const root = page.locator('html');
  await expect(root).toHaveClass(/dark/);
  const choose = async (name: string) => {
    await page.getByRole('button', { name: 'Appearance', exact: true }).click();
    await page.getByRole('menuitemradio', { name, exact: true }).click();
    await page.keyboard.press('Escape');
  };
  await choose('Light');
  await expect(root).not.toHaveClass(/dark/);
  await page.reload();
  await expect(root).not.toHaveClass(/dark/);
  await choose('Dark');
  await page.emulateMedia({ colorScheme: 'light' });
  await expect(root).toHaveClass(/dark/);
  for (const origin of [hiringOrigin, personnelOrigin, operatorOrigin]) {
    await page.goto(origin);
    await expect(page.getByRole('button', { name: 'Appearance', exact: true })).toBeVisible();
    await expect(root).toHaveClass(/dark/);
  }
  await page.goto(hiringOrigin);
  await choose('System');
  await expect(root).not.toHaveClass(/dark/);
  await page.emulateMedia({ colorScheme: 'dark' });
  await expect(root).toHaveClass(/dark/);
  await expect
    .poll(() =>
      page.evaluate(() => {
        const footer = document.querySelector('footer')!.getBoundingClientRect();
        return (
          Math.abs(footer.bottom + scrollY - document.documentElement.scrollHeight) < 2 &&
          footer.bottom >= innerHeight - 2
        );
      }),
    )
    .toBe(true);
  await page.screenshot({ path: '.artifacts/appearance/dark-desktop.png', fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await expect
    .poll(() => page.evaluate(() => document.documentElement.scrollWidth <= innerWidth))
    .toBe(true);
  await page.screenshot({ path: '.artifacts/appearance/dark-mobile.png', fullPage: true });
  await choose('Light');
  await page.screenshot({ path: '.artifacts/appearance/light-mobile.png', fullPage: true });
});
