import { createOrganization } from '../organizations';
import { expectScreen } from '../readiness';
import { expect, newAppContext, test, type Browser, type Page } from '../fixtures';
import { password, register, signOut } from '../identity';

test('native sign-in, organizations, history, suspension and logout', async ({ page, browser }) => {
  const user = `foundation-${Date.now()}`;
  await page.goto('/');
  await register(page, user);
  await page.getByRole('heading', { name: 'Your organizations', exact: true }).waitFor();
  await page.getByText('A fresh start', { exact: true }).waitFor();
  const session = await page.evaluate(async () => (await fetch('/api/session')).json());
  const firstName = `Aster ${user}`;
  const secondName = `Birch ${user}`;
  async function create(name: string) {
    await createOrganization(page, name);
    return page.url();
  }
  async function rename(name: string) {
    await page.getByLabel('Organization name').fill(name);
    await page.getByRole('button', { name: 'Save changes', exact: true }).click();
    await page.getByRole('heading', { name, exact: true }).waitFor();
  }
  const firstUrl = await create(firstName);
  await rename(`${firstName} revised`);
  await page.getByRole('link', { name: 'Your organizations', exact: false }).click();
  await create(secondName);
  await rename(`${secondName} revised`); // Same version as the first organization.
  await page.getByRole('link', { name: 'Your organizations', exact: false }).click();
  await page.getByRole('link', { name: new RegExp(`${firstName} revised`) }).click();
  if ((await page.getByLabel('Organization name').inputValue()) !== `${firstName} revised`)
    throw new Error('Switching cached organizations preserved the wrong form value.');
  await page.reload();
  await page.getByRole('heading', { name: `${firstName} revised`, exact: true }).waitFor();
  await page.getByRole('tab', { name: 'History', exact: true }).click();
  await page.getByText('Organization name updated', { exact: true }).waitFor();
  await page.getByRole('tab', { name: 'General', exact: true }).click();
  const originalSlug = new URL(firstUrl).pathname.split('/').at(-1)!;
  expect(originalSlug).toContain('aster-');
  const changedSlug = `aster-short-${user}`;
  await page.getByLabel('Organization address', { exact: true }).fill(changedSlug);
  await page.getByRole('button', { name: 'Update address', exact: true }).click();
  await expectScreen(
    page,
    new RegExp(`/organizations/${changedSlug}$`),
    page.getByLabel('Organization address', { exact: true }),
  );
  const changedUrl = page.url();
  // This is the account's fifth organization change today; a separate actor tests address restoration.
  await page.goto(firstUrl);
  await expectScreen(page, changedUrl, page.getByLabel('Organization address', { exact: true }));
  await page.getByRole('tab', { name: 'History', exact: true }).click();
  await page.getByText('Organization address changed', { exact: true }).first().waitFor();
  const redirectedWrite = await page.evaluate(
    async ({ alias, token }) => {
      const apiPath = new URL(alias).pathname.replace('/organizations/', '/api/organizations/');
      const current = await (await fetch(apiPath)).json();
      const response = await fetch(apiPath, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token },
        body: JSON.stringify({ name: current.name, expectedVersion: current.version }),
      });
      return {
        status: response.status,
        redirected: response.redirected,
        slug: (await response.json()).slug,
      };
    },
    { alias: firstUrl, token: session.csrfToken },
  );
  expect(redirectedWrite).toEqual({ status: 200, redirected: true, slug: changedSlug });

  await page.setViewportSize({ width: 390, height: 844 });
  if (await page.evaluate(() => document.documentElement.scrollWidth > innerWidth))
    throw new Error('The mobile organization screen overflows horizontally.');
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.getByRole('tab', { name: 'Membership', exact: true }).click();
  const founder = page.locator('.member').filter({ hasText: user });
  const suspend = founder.getByRole('button', { name: 'Suspend', exact: true });
  await expect(suspend).toBeDisabled();
  await admitSuccessor(page, browser, `successor-${Date.now()}`);
  await expect(suspend).toBeEnabled();
  await suspend.click();
  const confirmation = page.getByRole('alertdialog', { name: 'Suspend membership?' });
  await expect(confirmation).toContainText('They will lose access to this organization.');
  await expect(confirmation.getByRole('button', { name: 'Cancel', exact: true })).toBeFocused();
  await confirmation.getByRole('button', { name: 'Cancel', exact: true }).click();
  await expect(confirmation).toHaveCount(0);
  await expect(suspend).toBeFocused();
  await suspend.click();
  await confirmation.getByRole('button', { name: 'Suspend', exact: true }).click();
  await page.getByRole('heading', { name: `${secondName} revised`, exact: true }).waitFor();
  await page.getByRole('link', { name: 'Your organizations', exact: false }).click();
  await page.getByRole('heading', { name: 'Your organizations', exact: true }).waitFor();
  if (await page.getByRole('link', { name: new RegExp(firstName) }).count())
    throw new Error('A suspended organization remains selectable.');
  const denied = await page.request.get(firstUrl.replace('/organizations/', '/api/organizations/'));
  if (denied.status() !== 403)
    throw new Error('The same signed-in session retained suspended access.');
  await page.getByRole('link', { name: new RegExp(`${secondName} revised`) }).click();
  await page.getByRole('heading', { name: `${secondName} revised`, exact: true }).waitFor();
  await signOut(page);
  await page.getByRole('link', { name: 'Sign in or create an account' }).waitFor();
  await page.getByRole('link', { name: 'Sign in or create an account' }).click();
  await page.getByLabel('Username or email', { exact: false }).fill(user);
  await page.locator('#password').fill(password);
  await page.getByRole('button', { name: 'Sign In', exact: true }).click();
  await page.getByRole('heading', { name: `${secondName} revised`, exact: true }).waitFor();
  const returned = await page.evaluate(async () => (await fetch('/api/session')).json());
  if (session.user.id !== returned.user.id)
    throw new Error('Signing in again created another application account.');
  await expect(
    page.getByRole('heading', { name: `${secondName} revised`, exact: true }),
  ).toBeVisible();
});

test('restoring an organization address redirects the replaced address', async ({ page }) => {
  const user = `alias-restore-${Date.now()}`;
  const name = `Restore ${user}`;
  await page.goto('/');
  await register(page, user);
  await createOrganization(page, name);

  const originalUrl = page.url();
  const originalSlug = new URL(originalUrl).pathname.split('/').at(-1)!;
  const changedSlug = `new-${user}`;
  const address = page.getByLabel('Organization address', { exact: true });
  const update = page.getByRole('button', { name: 'Update address', exact: true });
  await address.fill(changedSlug);
  await update.click();
  await expectScreen(page, new RegExp(`/organizations/${changedSlug}$`), address);
  const changedUrl = page.url();
  await page.goto(originalUrl);
  await expectScreen(page, changedUrl, address);

  await address.fill(originalSlug);
  await update.click();
  await expectScreen(page, originalUrl, address);
  await page.goto(changedUrl);
  await expectScreen(page, originalUrl, address);
  await expect(address).toHaveValue(originalSlug);
});

test('an old organization address replaces the URL without losing People coverage filters', async ({
  page,
}, testInfo) => {
  const user = `alias-coverage-${Date.now()}`;
  await page.goto('/');
  await register(page, user);
  const originalSlug = await createOrganization(page, `Coverage ${user}`);
  const originalUrl = page.url();
  const session = await (await page.request.get('/api/session')).json();
  const granted = await page.request.put(
    `/api/organizations/${originalSlug}/business-grants/${session.user.id}`,
    {
      headers: { 'X-CSRF-TOKEN': session.csrfToken },
      data: { permission: 'time-reporting.coverage.view', isGranted: true, expectedVersion: 0 },
    },
  );
  expect(granted.ok()).toBe(true);

  const canonicalSlug = `new-${user}`;
  const address = page.getByLabel('Organization address', { exact: true });
  await address.fill(canonicalSlug);
  await page.getByRole('button', { name: 'Update address', exact: true }).click();
  await expectScreen(page, new RegExp(`/organizations/${canonicalSlug}$`), address);
  const canonicalUrl = page.url();

  await page.setViewportSize({ width: 390, height: 844 });
  const date = '2026-11-09';
  const search = `?coverage=people&period=Week&date=${date}`;
  await page.goto(`${originalUrl}${search}&unrecognized=ignored`);
  await expect(page).toHaveURL(`${canonicalUrl}${search}`);
  await expect(page.getByRole('tab', { name: 'Reporting coverage', selected: true })).toBeVisible();
  await expect(
    page.getByRole('tab', { name: 'People', exact: true, selected: true }),
  ).toBeVisible();
  await expect(page.getByRole('combobox', { name: 'Time span', exact: true })).toHaveValue('Week');
  await expect(page.getByLabel('Date in period', { exact: true })).toHaveValue(date);
  await expect(
    page.getByText('No people with linked accounts for this reporting period.', { exact: true }),
  ).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('canonical-people-coverage.png'),
    fullPage: true,
  });

  await page.goBack();
  await expectScreen(page, canonicalUrl, address);
});

async function admitSuccessor(founder: Page, browser: Browser, username: string) {
  const email = `${username}@example.test`;
  await founder.getByLabel('Recipient email').fill(email);
  await founder.getByRole('button', { name: 'Send invitation', exact: true }).click();
  const invite = founder.getByLabel('Invitation link', { exact: true });
  await expect(invite).toBeVisible();

  const context = await newAppContext(browser);
  try {
    const successor = await context.newPage();
    await successor.goto(await invite.inputValue());
    await register(successor, username, email);
    await successor.getByRole('button', { name: 'Accept invitation', exact: true }).click();
    await expect(
      successor.getByRole('link', { name: 'Open organization', exact: true }),
    ).toBeVisible();
  } finally {
    await context.close();
  }

  await founder.reload();
  await founder.getByRole('tab', { name: 'Membership', exact: true }).click();
  const member = founder.locator('.member').filter({ hasText: username });
  for (const label of [
    'Grant technical administration',
    'Grant business permission grant authority',
  ]) {
    await member.getByRole('button', { name: label, exact: true }).click();
    const decision = founder.getByRole('alertdialog', { name: 'Change administrative authority?' });
    await decision.getByRole('button', { name: label, exact: true }).click();
    await expect(decision).toBeHidden();
  }
  await expect(member.getByText('Administrator', { exact: true })).toBeVisible();
  await expect(member.getByText('Business grant authority', { exact: true })).toBeVisible();
}
