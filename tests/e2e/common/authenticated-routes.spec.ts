import { expectAddress } from '../readiness';
import { expect, test } from '@playwright/test';
import { register } from '../identity';
import {
  organizationOrigin,
  personnelOrigin,
  hiringOrigin,
  growthOrigin,
  operatorOrigin,
} from '../environment';
import { setTimeout } from 'node:timers/promises';

test('protected deep links start sign-in in the correct realm before child data loads @smoke', async ({
  page,
}) => {
  const businessRequests: string[] = [];
  page.on('request', (request) => {
    if (new URL(request.url()).pathname.startsWith('/api/organizations/'))
      businessRequests.push(request.url());
  });

  for (const [origin, path, realm] of [
    [organizationOrigin, '/organizations/guard-probe?section=history', 'umbrine'],
    [personnelOrigin, '/organizations/guard-probe/people', 'umbrine'],
    [hiringOrigin, '/organizations/guard-probe/criteria', 'umbrine'],
    [growthOrigin, '/organizations/guard-probe/skills', 'umbrine'],
    [operatorOrigin, '/installation', 'umbrine-workforce'],
  ]) {
    const login = page.waitForRequest((request) => {
      const url = new URL(request.url());
      return url.origin === origin && url.pathname === '/auth/login';
    });
    await page.goto(`${origin}${path}`);
    expect(new URL((await login).url()).searchParams.get('returnUrl')).toBe(path);
    await expectAddress(page, new RegExp(`/realms/${realm}/`));
    await expect(page.locator('#username')).toBeVisible();
  }

  expect(businessRequests).toEqual([]);
});

test('session permission failures and outages stay in recovery UI without a login loop @smoke', async ({
  page,
}) => {
  await page.goto('/');
  const stamp = Date.now();
  const organization = `Auth recovery ${stamp}`;
  await register(page, `auth-recovery-${stamp}`);
  await page.getByLabel('Organization name', { exact: true }).fill(organization);
  // Keep the real detail response pending beyond the default five-second UI assertion budget.
  let delayedDetails = false;
  await page.route(
    (url) =>
      url.origin === organizationOrigin && /^\/api\/organizations\/[^/]+$/.test(url.pathname),
    async (route) => {
      const response = await route.fetch();
      await setTimeout(6000);
      delayedDetails = true;
      await route.fulfill({ response });
    },
    { times: 1 },
  );
  const organizationLoaded = page.waitForResponse(
    (response) =>
      response.request().method() === 'GET' &&
      /^\/api\/organizations\/[^/]+$/.test(new URL(response.url()).pathname),
  );
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  const details = await organizationLoaded;
  expect(details.ok(), await details.text()).toBe(true);
  expect(delayedDetails).toBe(true);
  await expect(page.getByRole('heading', { name: organization, exact: true })).toBeVisible();
  const destination = page.url();
  const businessRequests: string[] = [];
  page.on('request', (request) => {
    if (new URL(request.url()).pathname.startsWith('/api/organizations/'))
      businessRequests.push(request.url());
  });
  for (const status of [403, 500]) {
    await page.route('**/api/session', (route) =>
      route.fulfill({ status, contentType: 'application/problem+json', body: '{}' }),
    );
    await page.goto(destination);
    await expect(page.getByRole('alert')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Try again', exact: true })).toBeVisible();
    await expectAddress(page, destination);
    expect(businessRequests).toEqual([]);
    await page.unroute('**/api/session');
    await page.getByRole('button', { name: 'Try again', exact: true }).click();
    await expect(page.getByRole('heading', { name: organization, exact: true })).toBeVisible();
    businessRequests.length = 0;
  }
  expect(businessRequests).toEqual([]);
});
