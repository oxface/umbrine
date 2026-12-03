import { expect, test } from '../fixtures';
import { helpOrigin, hiringOrigin, personnelOrigin, operatorOrigin } from '../environment';
import { mkdir } from 'node:fs/promises';
import { expectNoHorizontalOverflow } from '../layout';

test('appearance follows system and persists explicit choices across portals', async ({ page }) => {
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
  await page.screenshot({ path: '.artifacts/appearance/dark-desktop.png', fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
  await page.screenshot({ path: '.artifacts/appearance/dark-mobile.png', fullPage: true });
  await choose('Light');
  await page.screenshot({ path: '.artifacts/appearance/light-mobile.png', fullPage: true });
});

test('the Help shell keeps its footer below content', async ({ page }) => {
  await page.goto(helpOrigin);
  const footer = page.getByRole('contentinfo');
  await expect(footer).toBeVisible();
  await expect
    .poll(() =>
      footer.evaluateAll(([element]) => {
        if (!element) return false;
        const bounds = element.getBoundingClientRect();
        return (
          bounds.height > 0 &&
          Math.abs(bounds.bottom + scrollY - document.documentElement.scrollHeight) < 2 &&
          bounds.bottom >= innerHeight - 2
        );
      }),
    )
    .toBe(true);
});
