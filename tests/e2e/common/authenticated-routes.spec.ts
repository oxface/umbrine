import { createOrganization } from '../organizations';
import { deferred, expectAddress } from '../readiness';
import { expect, test } from '../fixtures';
import { register } from '../identity';
import {
  organizationOrigin,
  personnelOrigin,
  hiringOrigin,
  growthOrigin,
  operatorOrigin,
} from '../environment';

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
  await createOrganization(page, organization);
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

test('organization creation waits for details without waiting for history', async ({ page }) => {
  const stamp = Date.now();
  const name = `Organization readiness ${stamp}`;
  await page.goto('/');
  await register(page, `organization-readiness-${stamp}`);

  const releaseDetails = deferred();
  const historyRequested = deferred();
  const releaseHistory = deferred();
  await page.route('**/api/organizations/*', async (route) => {
    await releaseDetails.promise;
    await route.continue();
  });
  await page.route('**/api/organizations/*/history', async (route) => {
    historyRequested.resolve();
    await releaseHistory.promise;
    await route.continue();
  });

  const heading = page.getByRole('heading', { name, exact: true });
  try {
    await Promise.all([
      (async () => {
        await expect(page.getByText('Opening organization…', { exact: true })).toBeVisible();
        await expect(heading).toBeHidden();
        releaseDetails.resolve();
        await historyRequested.promise;
      })(),
      createOrganization(page, name),
    ]);
    await expect(heading).toBeVisible();
    await expect(page.getByRole('main')).toHaveAttribute('aria-busy', 'true');
    const history = page.waitForResponse((response) =>
      new URL(response.url()).pathname.endsWith('/history'),
    );
    releaseHistory.resolve();
    expect((await history).ok()).toBe(true);
  } finally {
    releaseDetails.resolve();
    releaseHistory.resolve();
  }
});
