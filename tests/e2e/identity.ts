import { readMail } from './mail';
import { openPopup } from './readiness';
import { expect, type Locator, type Page } from '@playwright/test';

export const password = 'Disposable-local-browser-test-2026!';

/** Registers through Keycloak, proves the mailbox through Mailpit, then sets the password. */
export async function register(
  page: Page,
  username: string,
  email = `${username}@example.test`,
  name = { first: 'Foundation', last: username },
) {
  await submitRegistration(page, username, email, name);
  await verifyEmail(page, email);
}

/**
 * Submits the Keycloak registration form. With email verification, Keycloak asks for no password
 * and issues no session until the mailbox link is followed.
 */
export async function submitRegistration(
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
  await page.getByRole('button', { name: 'Register', exact: true }).click();
  await expect(page.getByText('You need to verify your email address')).toBeVisible();
}

async function verifyEmail(page: Page, email: string) {
  const message = await readMail(page, email, /^Verify email$/);
  const link = /https?:\/\/\S+\/login-actions\/action-token\?\S+/.exec(message.Text)?.[0];
  expect(link, 'The verification email must carry its action link').toBeDefined();
  await page.goto(link!, { waitUntil: 'commit' });
  // The verified account sets its password; Keycloak then continues to the caller's portal page.
  await page.locator('#password-new').fill(password);
  await page.locator('#password-confirm').fill(password);
  await page.getByRole('button', { name: 'Submit', exact: true }).click();
}

/**
 * Collects uncaught errors from Umbrine pages, skipping Keycloak's `/realms/` pages. Keycloak 26's
 * keycloak.v2 registration page runs its password-policy script even when email verification
 * defers the password field, so that theme error is not an Umbrine page failure.
 */
export function collectPortalErrors(page: Page) {
  const errors: string[] = [];
  page.on('pageerror', (error) => {
    if (!new URL(page.url()).pathname.startsWith('/realms/')) errors.push(error.message);
  });

  return errors;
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
