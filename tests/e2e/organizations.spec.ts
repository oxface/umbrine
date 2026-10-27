import { expect, test } from '@playwright/test';

test('native sign-in, organizations, history, suspension and logout', async ({ page }) => {
  const user = `foundation-${Date.now()}`;
  await page.goto('/');
  const password = 'Disposable-local-browser-test-2026!';
  await page.getByRole('link', { name: 'Sign in or create an account' }).click();
  await page.getByRole('link', { name: 'Register', exact: true }).click();
  await page.getByLabel('Username', { exact: false }).fill(user);
  await page.locator('#password').fill(password);
  await page.locator('#password-confirm').fill(password);
  await page.getByLabel('Email', { exact: false }).fill(`${user}@example.test`);
  await page.getByLabel('First name', { exact: false }).fill('Foundation');
  await page.getByLabel('Last name', { exact: false }).fill('Reviewer');
  await page.getByRole('button', { name: 'Register', exact: true }).click();
  await page.getByRole('heading', { name: 'Your organizations', exact: true }).waitFor();
  await page.getByText('A fresh start', { exact: true }).waitFor();
  const session = await page.evaluate(async () => (await fetch('/api/session')).json());
  const firstName = `Aster ${user}`;
  const secondName = `Birch ${user}`;
  async function create(name: string) {
    await page.getByLabel('Organization name').fill(name);
    await page.getByRole('button', { name: 'Create organization', exact: true }).click();
    await page.getByRole('heading', { name, exact: true }).waitFor();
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
  await page.getByText('Organization name updated', { exact: true }).waitFor();
  const originalSlug = new URL(firstUrl).pathname.split('/').at(-1)!;
  expect(originalSlug).toContain('aster-');
  const changedSlug = `aster-short-${user}`;
  await page.getByLabel('Organization address', { exact: true }).fill(changedSlug);
  await page.getByRole('button', { name: 'Update address', exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`/organizations/${changedSlug}$`));
  const aliasUrl = page.url();
  await page.goto(firstUrl);
  await expect(page).toHaveURL(aliasUrl);
  await page.getByLabel('Organization address', { exact: true }).fill(originalSlug);
  await page.getByRole('button', { name: 'Update address', exact: true }).click();
  await expect(page).toHaveURL(firstUrl);
  await page.goto(aliasUrl);
  await expect(page).toHaveURL(firstUrl);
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
    { alias: aliasUrl, token: session.csrfToken },
  );
  expect(redirectedWrite).toEqual({ status: 200, redirected: true, slug: originalSlug });

  await page.setViewportSize({ width: 390, height: 844 });
  if (await page.evaluate(() => document.documentElement.scrollWidth > innerWidth))
    throw new Error('The mobile organization screen overflows horizontally.');
  await page.setViewportSize({ width: 1440, height: 1000 });
  // Exercise the same confirmation used by an interactive user.
  page.once('dialog', (dialog) => dialog.accept());
  await page.getByRole('button', { name: 'Suspend', exact: true }).click();
  await page.getByRole('heading', { name: 'Your organizations', exact: true }).waitFor();
  if (await page.getByRole('link', { name: new RegExp(firstName) }).count())
    throw new Error('A suspended organization remains selectable.');
  const denied = await page.request.get(firstUrl.replace('/organizations/', '/api/organizations/'));
  if (denied.status() !== 403)
    throw new Error('The same signed-in session retained suspended access.');
  await page.getByRole('link', { name: new RegExp(`${secondName} revised`) }).click();
  await page.getByRole('heading', { name: `${secondName} revised`, exact: true }).waitFor();
  await page.getByRole('button', { name: 'Sign out', exact: true }).click();
  await page.getByRole('link', { name: 'Sign in or create an account' }).waitFor();
  await page.getByRole('link', { name: 'Sign in or create an account' }).click();
  await page.getByLabel('Username or email', { exact: false }).fill(user);
  await page.locator('#password').fill(password);
  await page.getByRole('button', { name: 'Sign In', exact: true }).click();
  await page.getByRole('heading', { name: 'Your organizations', exact: true }).waitFor();
  const returned = await page.evaluate(async () => (await fetch('/api/session')).json());
  if (session.user.id !== returned.user.id)
    throw new Error('Signing in again created another application account.');
  await page.getByRole('link', { name: new RegExp(`${secondName} revised`) }).waitFor();
  await expect(
    page.getByRole('heading', { name: 'Your organizations', exact: true }),
  ).toBeVisible();
});
