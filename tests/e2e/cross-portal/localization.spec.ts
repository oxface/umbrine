import { openPopup } from '../readiness';
import { expect, test } from '@playwright/test';
import { fileURLToPath } from 'node:url';
import { register } from '../identity';

test('locale changes update mounted UI, preserve a pending draft and use English fallback', async ({
  page,
}) => {
  const moduleUrl = `/@fs${fileURLToPath(new URL('../../packages/i18n/src/index.ts', import.meta.url))}`;
  await page.goto('/');
  await register(page, `localization-${Date.now()}`);
  await page.getByLabel('Organization name', { exact: true }).fill('Locale Studio');
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Locale Studio', exact: true })).toBeVisible();
  await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
  await page.getByRole('tab', { name: 'Direct grants', exact: true }).click();
  const manage = page.getByRole('checkbox', { name: /^Manage people/ });
  await manage.check();
  await expect(manage).toBeEnabled();
  await openPopup(
    page.getByRole('button', { name: 'Apps', exact: true, includeHidden: true }),
    page.getByRole('menu'),
  );
  await page.getByRole('menuitem', { name: 'Personnel', exact: true }).click();
  await page.getByRole('button', { name: 'New person draft', exact: true }).click();
  let release = () => {};
  let started = () => {};
  const gate = new Promise<void>((resolve) => {
    release = resolve;
  });
  const saving = new Promise<void>((resolve) => {
    started = resolve;
  });
  await page.route('**/api/organizations/**/personnel/people/*/draft', async (route) => {
    started();
    await gate;
    await route.continue();
  });
  await page.getByLabel('Display name', { exact: true }).fill('Draft retained');
  await saving;
  try {
    const result = await page.evaluate(async (url) => {
      const { i18n, formatNumber, problemMessage } = await import(url);
      // A test-only partial language bundle proves the runtime path without shipping an unreviewed locale.
      i18n.options.supportedLngs.push('de');
      i18n.addResourceBundle('de', 'personnel', {
        'personView.displayName': 'Anzeigename',
        'personView.personDraft': 'Personenentwurf',
      });
      i18n.addResourceBundle('de', 'common', {
        'save-status.saving': 'Entwurf wird gespeichert…',
        'save-status.saved': 'Entwurf gespeichert',
        'collection.open': '{{name}} öffnen',
        'collection-pagination.empty_one': '{{count}} Ergebnis',
        'collection-pagination.empty_other': '{{count}} Ergebnisse',
      });
      i18n.addResourceBundle('de', 'errors', {
        'request.failed': 'Die Anfrage konnte nicht abgeschlossen werden.',
      });
      await i18n.changeLanguage('de');
      return {
        number: formatNumber(1234.5),
        one: i18n.t((r: Record<string, string>) => r['collection-pagination.empty'], {
          ns: 'common',
          count: 1,
        }),
        many: i18n.t((r: Record<string, string>) => r['collection-pagination.empty'], {
          ns: 'common',
          count: 3,
        }),
        open: i18n.t((r: Record<string, string>) => r['collection.open'], {
          ns: 'common',
          name: 'Draft retained',
        }),
        unknownError: problemMessage('future.unknown'),
      };
    }, moduleUrl);
    expect(result).toEqual({
      number: '1.234,5',
      one: '1 Ergebnis',
      many: '3 Ergebnisse',
      open: 'Draft retained öffnen',
      unknownError: 'Die Anfrage konnte nicht abgeschlossen werden.',
    });
    await expect(page.locator('html')).toHaveAttribute('lang', 'de');
    await expect(page.locator('html')).toHaveAttribute('dir', 'ltr');
    await expect(page.getByRole('heading', { name: 'Personenentwurf', exact: true })).toBeVisible();
    await expect(page.getByLabel('Anzeigename', { exact: true })).toHaveValue('Draft retained');
    await expect(page.getByLabel('Contact email (optional)', { exact: true })).toBeVisible();
    await expect(
      page.getByRole('status').filter({ hasText: 'Entwurf wird gespeichert…' }),
    ).toBeVisible();
  } finally {
    release();
  }
  await expect(page.getByRole('status').filter({ hasText: 'Entwurf gespeichert' })).toBeVisible();
  await page.evaluate(async (url) => {
    const { i18n } = await import(url);
    await i18n.changeLanguage('en');
  }, moduleUrl);
  await expect(page.getByLabel('Display name', { exact: true })).toHaveValue('Draft retained');
  await expect(page.locator('html')).toHaveAttribute('lang', 'en');
});
