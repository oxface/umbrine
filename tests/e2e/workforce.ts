import { newAppContext } from './fixtures';
import { expectAddress } from './readiness';
import { expect, type Browser, type Page } from '@playwright/test';
import { operatorOrigin } from './environment';
import { password } from './identity';

export async function signInWorkforce(page: Page, username = 'workforce-admin') {
  await page.goto(operatorOrigin);
  await page.getByRole('button', { name: 'Sign in with workforce account', exact: true }).click();
  await expectAddress(page, /\/realms\/umbrine-workforce\//);
  await page.getByLabel('Username', { exact: false }).fill(username);
  await page.locator('#password').fill(password);
  await page.getByRole('button', { name: 'Sign In', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Organizations', exact: true })).toBeVisible({
    timeout: 15000,
  });
}

// Seed through the real staff boundary, not direct SQL or an allowance bypass.
export async function fundOrganization(browser: Browser, slug: string) {
  const context = await newAppContext(browser, { ignoreHTTPSErrors: true });
  try {
    const page = await context.newPage();
    await signInWorkforce(page);
    const session = (await (await context.request.get(`${operatorOrigin}/api/session`)).json()) as {
      csrfToken: string;
    };
    for (const path of ['/installation', `/organizations/${slug}/allowance`]) {
      const url = `${operatorOrigin}/api/operations${path}`;
      const overview = (await (await context.request.get(url)).json()) as {
        policy: { version: number };
      };
      const response = await context.request.put(url, {
        headers: { 'X-CSRF-TOKEN': session.csrfToken },
        data: {
          monthlyCalls: 1000,
          monthlyTokens: 100_000_000,
          expectedVersion: overview.policy.version,
          reason: 'Disposable Hiring journey allowance',
        },
      });
      expect(response.ok()).toBe(true);
    }
  } finally {
    await context.close();
  }
}
