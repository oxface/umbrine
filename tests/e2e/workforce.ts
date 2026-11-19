import { newAppContext } from './fixtures';
import { expectAddress } from './readiness';
import { expect, type APIRequestContext, type Browser, type Page } from '@playwright/test';
import { operatorOrigin } from './environment';
import { password } from './identity';
import type { components } from '../../packages/api-client/src/generated/operator';

type AllowancePolicy = components['schemas']['AllowancePolicy'];
const fixtureLimits = { monthlyCalls: 1000, monthlyTokens: 100_000_000 };

async function readPolicy(request: APIRequestContext, url: string) {
  const response = await request.get(url);
  expect(response.ok(), 'Read current inference allowance').toBe(true);
  return ((await response.json()) as components['schemas']['AllowanceOverview']).policy;
}

function coversFixture(policy: AllowancePolicy) {
  return (
    Number(policy.monthlyCalls) >= fixtureLimits.monthlyCalls &&
    Number(policy.monthlyTokens) >= fixtureLimits.monthlyTokens
  );
}

async function ensureInstallationAllowance(
  request: APIRequestContext,
  headers: Record<string, string>,
) {
  const url = `${operatorOrigin}/api/operations/installation`;
  const policy = await readPolicy(request, url);
  if (coversFixture(policy)) return;

  const response = await request.put(url, {
    headers,
    data: {
      monthlyCalls: Math.max(Number(policy.monthlyCalls), fixtureLimits.monthlyCalls),
      monthlyTokens: Math.max(Number(policy.monthlyTokens), fixtureLimits.monthlyTokens),
      expectedVersion: policy.version,
      reason: 'Disposable inference fixture installation allowance',
    },
  });
  if (response.status() === 409) {
    // Another fixture can win the initial write. Require its policy to cover the same budget.
    expect(coversFixture(await readPolicy(request, url)), 'Concurrent installation allowance').toBe(
      true,
    );
  } else {
    expect(response.ok(), 'Set disposable installation allowance').toBe(true);
  }
}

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
    const response = await context.request.get(`${operatorOrigin}/api/session`);
    expect(response.ok(), 'Read authenticated workforce session').toBe(true);
    const session = (await response.json()) as { csrfToken: string };
    const headers = { 'X-CSRF-TOKEN': session.csrfToken };
    await ensureInstallationAllowance(context.request, headers);

    const url = `${operatorOrigin}/api/operations/organizations/${slug}/allowance`;
    const policy = await readPolicy(context.request, url);
    const updated = await context.request.put(url, {
      headers,
      data: {
        ...fixtureLimits,
        expectedVersion: policy.version,
        reason: 'Disposable journey organization allowance',
      },
    });
    expect(updated.ok(), 'Set disposable organization allowance').toBe(true);
  } finally {
    await context.close();
  }
}
