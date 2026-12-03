import { openPopup } from './readiness';
import { expect, type Locator, type Page } from '@playwright/test';

export const password = 'Disposable-local-browser-test-2026!';

export async function register(
  page: Page,
  username: string,
  email = `${username}@example.test`,
  name = { first: 'Foundation', last: username },
) {
  const welcome = page.getByRole('link', { name: 'Sign in or create an account' });
  const registration = page.getByRole('link', { name: 'Register', exact: true });
  await welcome.or(registration).waitFor({ state: 'visible' });
  // Wait for the identity UI, not the click's implicit cross-origin navigation wait.
  if (await welcome.isVisible()) await followIdentityLink(welcome, /^\/auth\/login(?:\?|$)/);
  await followIdentityLink(registration, /\/login-actions\/registration(?:\?|$)/);
  await page.getByLabel('Username', { exact: false }).fill(username);
  await page.getByLabel('Email', { exact: false }).fill(email);
  await page.getByLabel('First name', { exact: false }).fill(name.first);
  await page.getByLabel('Last name', { exact: false }).fill(name.last);
  await page.locator('#password').fill(password);
  await page.locator('#password-confirm').fill(password);
  await page.getByRole('button', { name: 'Register', exact: true }).click();
}

async function followIdentityLink(link: Locator, path: RegExp) {
  await expect(link).toHaveAttribute('href', path);
  const page = link.page();
  const destination = new URL((await link.getAttribute('href'))!, page.url());
  await page.goto(destination.href, { waitUntil: 'commit' });
}

export async function signOut(page: Page) {
  await openPopup(
    page.getByRole('button', { name: 'Account menu', exact: true, includeHidden: true }),
    page.getByRole('menu'),
  );
  await page.getByRole('menuitem', { name: 'Sign out', exact: true }).click();
}
