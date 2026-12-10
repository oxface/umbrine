import { createOrganization } from '../organizations';
import { expectAddress, expectScreen, openPopup } from '../readiness';
import { newAppContext, expect, test } from '../fixtures';
import { mkdir } from 'node:fs/promises';
import { operatorOrigin, organizationOrigin } from '../environment';
import { signInWorkforce } from '../workforce';
import { register } from '../identity';

test('Workforce administration isolates identities and audits allowance edits on desktop and mobile', async ({
  page,
  browser,
}, testInfo) => {
  test.setTimeout(120_000);
  const stamp = Date.now();
  const slug = await test.step('Register customer and provision organization', async () => {
    await page.goto('/');
    await register(page, `workforce-customer-${stamp}`);
    return createOrganization(page, `Workforce ${stamp}`);
  });
  expect((await page.request.get(`${operatorOrigin}/api/session`)).status()).toBe(401);
  await openPopup(
    page.getByRole('button', { name: 'Apps', exact: true, includeHidden: true }),
    page.getByRole('menu'),
  );
  await expect(page.getByRole('menuitem', { name: /Workforce|Umbral/ })).toHaveCount(0);
  await page.keyboard.press('Escape');
  await expect(page.getByRole('menu', { name: 'Apps', exact: true })).toHaveCount(0);

  const staff = await newAppContext(browser);
  try {
    const workforce = await staff.newPage();
    await test.step('Sign in through the workforce realm', () => signInWorkforce(workforce));
    await openPopup(
      workforce.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
      workforce.getByRole('dialog'),
    );
    await workforce.getByRole('link', { name: 'Installation allowance', exact: true }).click();
    await expect(
      workforce.getByRole('heading', { name: 'Installation allowance', exact: true }),
    ).toBeVisible();
    await workforce.getByRole('link', { name: 'Umbral', exact: true }).click();
    expect((await staff.request.get(`${organizationOrigin}/api/session`)).status()).toBe(401);
    await workforce.getByLabel('Search organizations', { exact: true }).fill(`Workforce ${stamp}`);
    const organizationLink = workforce.getByRole('link', {
      name: `Workforce ${stamp}`,
      exact: true,
    });
    await expect(
      workforce.getByRole('columnheader', { name: 'Availability', exact: true }),
    ).toBeVisible();
    const row = workforce.getByRole('row').filter({ has: organizationLink });
    // The native name link keeps new-tab and keyboard behavior.
    const opened = staff.waitForEvent('page');
    await organizationLink.click({ modifiers: ['ControlOrMeta'] });
    const otherTab = await opened;
    await expectAddress(otherTab, `${operatorOrigin}/organizations/${slug}`);
    await otherTab.close();
    await organizationLink.focus();
    await organizationLink.press('Enter');
    await expectScreen(
      workforce,
      `${operatorOrigin}/organizations/${slug}`,
      workforce.getByRole('heading', { name: `Workforce ${stamp}`, exact: true }),
    );
    await workforce.getByRole('link', { name: 'Umbral', exact: true }).click();
    await workforce.getByLabel('Search organizations', { exact: true }).fill(`Workforce ${stamp}`);
    // Opening from a non-link cell exercises the shared row action.
    await row.getByRole('cell').nth(1).click();
    await expectScreen(
      workforce,
      `${operatorOrigin}/organizations/${slug}`,
      workforce.getByRole('heading', { name: `Workforce ${stamp}`, exact: true }),
    );
    await workforce.getByRole('button', { name: 'Edit limits', exact: true }).click();
    await workforce.getByRole('textbox', { name: 'Monthly call limit', exact: true }).fill('20');
    await workforce
      .getByRole('textbox', { name: 'Monthly reserved-token limit', exact: true })
      .fill('200000');
    await workforce.getByLabel('Reason', { exact: true }).fill('Manual trial approved');
    await workforce.getByRole('button', { name: 'Save allowance', exact: true }).click();
    await expect(
      workforce.getByRole('status').filter({ hasText: 'Allowance saved.' }),
    ).toBeVisible();
    await workforce.getByRole('tab', { name: 'Allowance history', exact: true }).click();
    await expect(
      workforce.getByRole('region', { name: 'Allowance history', exact: true }),
    ).toContainText('Manual trial approved');
    await test.step('Customer can inspect credits and independently disable assistance', async () => {
      await page.getByRole('tab', { name: 'AI assistance', exact: true }).click();
      const enabled = page.getByRole('checkbox', {
        name: 'Enable AI assistance for this organization',
        exact: true,
      });
      const save = page.getByRole('button', { name: 'Save AI assistance setting', exact: true });
      const reason = page.getByLabel('Reason for this change', { exact: true });
      const credits = page
        .getByText('Monthly token credits', { exact: true })
        .locator('..')
        .locator('dd');
      await expect(credits).toHaveText('200,000');
      await expect(enabled).toBeChecked();
      await enabled.click();
      await reason.fill('Organization pauses AI assistance');
      await save.click();
      await expect(page.getByText('AI assistance setting saved.', { exact: true })).toBeVisible();
      await expect(
        page.getByText('AI assistance is disabled for this organization.', { exact: true }),
      ).toBeVisible();
      await expect(credits).toHaveText('200,000');
      await page.reload();
      await page.getByRole('tab', { name: 'AI assistance', exact: true }).click();
      await expect(enabled).not.toBeChecked();
      await expect(credits).toHaveText('200,000');
      await page.setViewportSize({ width: 390, height: 844 });
      await expect
        .poll(() =>
          page.evaluate(
            () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
          ),
        )
        .toBe(0);
      await page.screenshot({
        path: testInfo.outputPath('customer-ai-allowance-mobile.png'),
        fullPage: true,
      });
      await enabled.click();
      await reason.fill('Organization resumes AI assistance');
      await save.click();
      await expect(page.getByText('AI assistance setting saved.', { exact: true })).toBeVisible();
      await expect(
        page.getByText('AI assistance is enabled for this organization.', { exact: true }),
      ).toBeVisible();
      await expect(credits).toHaveText('200,000');
      await page.setViewportSize({ width: 1280, height: 900 });
    });
    await workforce.getByRole('tab', { name: 'Overview', exact: true }).click();
    await workforce.reload();
    await workforce.getByRole('button', { name: 'Edit limits', exact: true }).click();
    await expect(
      workforce.getByRole('textbox', { name: 'Monthly call limit', exact: true }),
    ).toHaveValue('20');
    await workforce.setViewportSize({ width: 390, height: 844 });
    await workforce.getByLabel('Reason', { exact: true }).fill('Trial ended');
    await workforce.getByRole('button', { name: 'Revoke allowance', exact: true }).click();
    await workforce
      .getByRole('alertdialog')
      .getByRole('button', { name: 'Revoke allowance', exact: true })
      .click();
    await expect(workforce.getByRole('dialog', { name: 'Edit limits', exact: true })).toHaveCount(
      0,
    );
    await workforce.getByRole('button', { name: 'Edit limits', exact: true }).click();
    await expect(
      workforce.getByRole('textbox', { name: 'Monthly call limit', exact: true }),
    ).toHaveValue('0');
    await workforce
      .getByRole('dialog', { name: 'Edit limits', exact: true })
      .getByRole('button', { name: 'Close', exact: true })
      .click();
    await workforce.getByRole('tab', { name: 'Allowance history', exact: true }).click();
    await expect(
      workforce.getByRole('region', { name: 'Allowance history', exact: true }),
    ).toContainText('Trial ended');
    expect(await workforce.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
      true,
    );
    await mkdir('.artifacts/workforce', { recursive: true });
    await workforce.screenshot({ path: '.artifacts/workforce/mobile.png', fullPage: true });
    await workforce.setViewportSize({ width: 1280, height: 900 });
    await workforce.screenshot({ path: '.artifacts/workforce/desktop.png', fullPage: true });
    await workforce.getByRole('link', { name: 'Umbral', exact: true }).first().click();
    await expect(
      workforce.getByRole('heading', { name: 'Organizations', exact: true }),
    ).toBeVisible();
    // A second document of the same portal must not keep protected data after this sign-out.
    const retained = await staff.newPage();
    await retained.goto(`${operatorOrigin}/installation`);
    const retainedAllowance = retained.getByRole('heading', {
      name: 'Installation allowance',
      exact: true,
    });
    await expect(retainedAllowance).toBeVisible();
    await workforce.bringToFront();
    await openPopup(
      workforce.getByRole('button', { name: 'Account menu', exact: true, includeHidden: true }),
      workforce.getByRole('menu'),
    );
    await workforce.getByRole('menuitem', { name: 'Sign out', exact: true }).click();
    await expect(
      workforce.getByRole('button', { name: 'Sign in with workforce account', exact: true }),
    ).toBeVisible();
    await expect(retainedAllowance).toHaveCount(0);
    await expect(
      retained.getByRole('button', { name: 'Sign in with workforce account', exact: true }),
    ).toBeVisible();
  } finally {
    await staff.close();
  }
  const reader = await newAppContext(browser);
  try {
    const workforce = await reader.newPage();
    await signInWorkforce(workforce, 'workforce-reader');
    await workforce.goto(`${operatorOrigin}/organizations/${slug}`);
    await expect(
      workforce.getByText('You have read-only workforce access.', { exact: true }),
    ).toBeVisible();
    await expect(
      workforce.getByRole('button', { name: 'Save allowance', exact: true }),
    ).toHaveCount(0);
    expect(
      (
        await workforce.request.put(
          `${operatorOrigin}/api/operations/organizations/${slug}/allowance`,
          { data: { monthlyCalls: 1, monthlyTokens: 1, expectedVersion: 2, reason: 'forbidden' } },
        )
      ).status(),
    ).toBe(403);
  } finally {
    await reader.close();
  }
});
