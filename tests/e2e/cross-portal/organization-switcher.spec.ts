import { createOrganization } from '../organizations';
import { deferred, expectScreen, openPopup, expectSaved } from '../readiness';
import { personnelOrigin } from '../environment';
import { expect, test } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';

test('each portal selects a sole organization and switches organization without carrying record context', async ({
  page,
}, testInfo) => {
  const stamp = Date.now();
  const first = `Maple ${stamp}`;
  const second = `Willow ${stamp}`;
  await page.goto('/');
  await register(page, `org-switcher-${stamp}`);

  async function create(name: string) {
    const slug = await createOrganization(page, name);
    await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
    await page.getByRole('tab', { name: 'Direct grants', exact: true }).click();
    const manage = page.getByRole('checkbox', { name: /^Manage people/ });
    await manage.check();
    await expect(manage).toBeEnabled();
    return slug;
  }

  async function switchOrganization(name: string) {
    await page.getByRole('combobox', { name: 'Switch organization', exact: true }).fill(name);
    await page.getByRole('option', { name, exact: true }).click();
  }

  async function switchApp(name: string) {
    await openPopup(
      page.getByRole('button', { name: 'Apps', exact: true, includeHidden: true }),
      page.getByRole('menu'),
    );
    await page.getByRole('menuitem', { name, exact: true }).click();
  }

  const firstSlug = await create(first);
  await page.goto('/');
  await expectScreen(
    page,
    new RegExp(`/organizations/${firstSlug}$`),
    page.getByRole('heading', { name: first, exact: true }),
  );
  await page.goto(personnelOrigin);
  await expectScreen(
    page,
    new RegExp(`/organizations/${firstSlug}/people$`),
    page.getByRole('heading', { name: 'People', exact: true }),
  );
  await expect(
    page.getByRole('combobox', { name: 'Switch organization', exact: true }),
  ).toHaveValue(first);
  await switchApp('Organization');
  await page.getByRole('combobox', { name: 'Switch organization', exact: true }).click();
  await page.getByRole('button', { name: 'Manage organizations', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: 'Your organizations', exact: true }),
  ).toBeVisible();
  const secondSlug = await create(second);
  await switchOrganization(first);
  await expectScreen(
    page,
    new RegExp(`/organizations/${firstSlug}$`),
    page.getByRole('heading', { name: first, exact: true }),
  );
  await expect(page.getByRole('heading', { name: first, exact: true })).toBeVisible();
  const startup = deferred();
  const peopleResponse = deferred();
  let startupScriptRequested = false;
  let peopleRequested = false;
  await page.route(
    (url) =>
      url.origin === new URL(personnelOrigin).origin &&
      url.pathname === `/api/organizations/${firstSlug}/personnel/people`,
    async (request) => {
      peopleRequested = true;
      await peopleResponse.promise;
      await request.continue();
    },
    { times: 1 },
  );
  await page.route(
    (url) => url.origin === new URL(personnelOrigin).origin && url.pathname.endsWith('.js'),
    async (request) => {
      if (request.request().resourceType() !== 'script') return request.fallback();
      startupScriptRequested = true;
      await startup.promise;
      await request.continue();
    },
  );
  const switching = switchApp('Personnel');
  try {
    await expect.poll(() => startupScriptRequested).toBe(true);
    await expect(page.locator('#root')).toBeEmpty();
    await expect(page.locator('#portal-startup')).toBeVisible();
    await page.screenshot({ path: testInfo.outputPath('portal-startup.png') });
    startup.resolve();
    await switching;

    await expect.poll(() => peopleRequested).toBe(true);
    await expect(page.locator('main')).toHaveAttribute('aria-busy', 'true');
    await page.screenshot({ path: testInfo.outputPath('portal-during-first-read.png') });
    await expect(page.locator('#portal-startup')).toBeVisible();
    await expect(page.getByRole('heading', { name: 'People', exact: true })).toBeHidden();
  } finally {
    startup.resolve();
    peopleResponse.resolve();
    await switching;
  }

  await expectScreen(
    page,
    new RegExp(`/organizations/${firstSlug}/people$`),
    page.getByRole('heading', { name: 'People', exact: true }),
  );
  await expect(page.locator('#portal-startup')).toBeHidden();
  await page.screenshot({ path: testInfo.outputPath('portal-first-screen.png') });
  await page.getByRole('button', { name: 'New person draft', exact: true }).click();
  await page.getByLabel('Display name', { exact: true }).fill('Maple person');
  await expectSaved(page);
  await switchOrganization(second);
  await expectScreen(
    page,
    new RegExp(`/organizations/${secondSlug}/people$`),
    page.getByRole('heading', { name: 'People', exact: true }),
  );
  await expect(page.getByText('No people recorded yet.', { exact: true })).toBeVisible();
  await expect(page.getByText('Maple person', { exact: true })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Account menu', exact: true })).not.toHaveCSS(
    'transition-property',
    /\ball\b|padding/,
  );
  await page.setViewportSize({ width: 320, height: 740 });
  await switchOrganization(first);
  await expectScreen(
    page,
    new RegExp(`/organizations/${firstSlug}/people$`),
    page.getByRole('heading', { name: 'People', exact: true }),
  );
  await expect(page.getByRole('link', { name: 'Maple person', exact: true })).toBeVisible();
  await expect(
    page.getByRole('combobox', { name: 'Switch organization', exact: true }),
  ).toHaveValue(first);
  await expectNoHorizontalOverflow(page);
  await page
    .getByRole('link', { name: 'Help (opens in a new tab)', exact: true })
    .click({ trial: true });
  await switchApp('Organization');
  await expectScreen(
    page,
    new RegExp(`/organizations/${firstSlug}$`),
    page.getByRole('heading', { name: first, exact: true }),
  );
});
