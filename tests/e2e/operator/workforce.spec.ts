import { expectAddress, expectScreen, openPopup } from '../readiness';
import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { operatorOrigin, organizationOrigin } from '../environment';
import { signInWorkforce } from '../workforce';
import { register } from '../identity';

test('Workforce administration isolates identities and audits allowance edits on desktop and mobile', async ({
  page,
  browser,
}) => {
  const stamp = Date.now();
  await page.goto('/');
  await register(page, `workforce-customer-${stamp}`);
  await page.getByLabel('Organization name', { exact: true }).fill(`Workforce ${stamp}`);
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: `Workforce ${stamp}`, exact: true }),
  ).toBeVisible();
  const slug = new URL(page.url()).pathname.split('/').at(-1)!;
  expect((await page.request.get(`${operatorOrigin}/api/session`)).status()).toBe(401);
  await openPopup(
    page.getByRole('button', { name: 'Apps', exact: true, includeHidden: true }),
    page.getByRole('menu'),
  );
  await expect(page.getByRole('menuitem', { name: /Workforce|Umbral/ })).toHaveCount(0);

  const staff = await browser.newContext({ ignoreHTTPSErrors: true });
  try {
    const workforce = await staff.newPage();
    await signInWorkforce(workforce);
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
    await expect(workforce.getByRole('columnheader')).toHaveCount(2);
    const row = workforce.getByRole('row').filter({ has: organizationLink });
    // A nested command must not trigger the row's navigation.
    await row.evaluate((element) => {
      const button = document.createElement('button');
      button.textContent = 'Test row command';
      button.onclick = () => {
        button.dataset.executed = 'true';
      };
      element.querySelector('td')!.append(button);
    });
    const command = row.getByRole('button', { name: 'Test row command', exact: true });
    await command.click();
    await expect(command).toHaveAttribute('data-executed', 'true');
    await expectAddress(workforce, `${operatorOrigin}/`);
    await command.evaluate((element) => element.remove());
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
    await expect(
      workforce.getByRole('heading', { name: `Workforce ${stamp}`, exact: true }),
    ).toBeVisible();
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
    await openPopup(
      workforce.getByRole('button', { name: 'Account menu', exact: true, includeHidden: true }),
      workforce.getByRole('menu'),
    );
    await workforce.getByRole('menuitem', { name: 'Sign out', exact: true }).click();
    await expect(
      workforce.getByRole('button', { name: 'Sign in with workforce account', exact: true }),
    ).toBeVisible();
  } finally {
    await staff.close();
  }
  const reader = await browser.newContext({ ignoreHTTPSErrors: true });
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
