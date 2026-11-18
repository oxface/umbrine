import { mkdir, writeFile, chmod } from 'node:fs/promises';
import { resolve, sep } from 'node:path';
import { expect, request } from '@playwright/test';

export function origin(value) {
  const url = new URL(value);
  if (
    !['localhost', '127.0.0.1', '[::1]'].includes(url.hostname) ||
    !['http:', 'https:'].includes(url.protocol) ||
    url.username ||
    url.password ||
    url.pathname !== '/' ||
    url.search ||
    url.hash
  )
    throw new Error('Browser review requires an exact loopback origin.');
  return url.origin;
}

export async function verifyEnvironment(origins) {
  const client = await request.newContext({ ignoreHTTPSErrors: true });
  try {
    for (const value of Object.values(origins)) {
      const response = await client.get(`${origin(value)}/api/development/browser-environment`);
      if (!response.ok()) throw new Error('No development browser environment marker.');
      const marker = await response.json();
      if (marker.profile !== 'e2e' || marker.inference !== 'deterministic')
        throw new Error(
          'Browser environment or inference mode does not match the requested profile.',
        );
    }
  } finally {
    await client.dispose();
  }
}

export async function signIn(browser, origins, identityOrigin, username, password, fixturePortal) {
  const context = await browser.newContext({ ignoreHTTPSErrors: true });
  const page = await context.newPage();
  const signInOrigin = fixturePortal ? origins[fixturePortal] : origins.organization;
  await page.goto(
    fixturePortal ? `${signInOrigin}/auth/login?returnUrl=%2Fapi%2Fsession` : signInOrigin,
    { waitUntil: 'domcontentloaded' },
  );
  if (!fixturePortal)
    await page.getByRole('link', { name: 'Sign in or create an account', exact: true }).click();
  await page.locator('#username').waitFor();
  const loginUrl = new URL(page.url());
  if (loginUrl.origin !== identityOrigin || !loginUrl.pathname.startsWith('/realms/umbrine/'))
    throw new Error('The login form does not belong to this AppHost realm.');
  await page.locator('#username').fill(username);
  await page.locator('#password').fill(password);
  await page.locator('#kc-login').click();
  await page.waitForURL(
    (url) => url.origin === signInOrigin && (!fixturePortal || url.pathname === '/api/session'),
    { timeout: 30_000 },
  );
  // Let the browser establish its authenticated session/cookie before the API client captures a
  // request token. Two first-session requests can otherwise mint different antiforgery cookies.
  if (!fixturePortal)
    await expect(page.getByRole('button', { name: 'Account menu', exact: true })).toBeVisible();
  const response = await context.request.get(`${signInOrigin}/api/session`);
  if (!response.ok()) throw new Error('Review sign-in did not establish an Umbrine session.');
  let session = await response.json();
  const userId = session.user.id;
  // Localhost ports share cookies. Keep the IdP session, but force each portal through OIDC
  // so a shared application cookie cannot hide a missing redirect URI in a persisted realm.
  for (const value of fixturePortal ? [] : Object.values(origins)) {
    await context.clearCookies({ name: /^__Host-umbrine/ });
    await page.goto(value, { waitUntil: 'domcontentloaded' });
    await page.getByRole('link', { name: 'Sign in or create an account', exact: true }).click();
    await page.waitForURL((url) => url.origin === value, { timeout: 30_000 });
    await expect(page.getByRole('button', { name: 'Account menu', exact: true })).toBeVisible();
    const portalSession = await context.request.get(`${value}/api/session`);
    if (!portalSession.ok())
      throw new Error('Portal sign-in did not establish an Umbrine session.');
    session = await portalSession.json();
    if (session.user.id !== userId)
      throw new Error('The signed-in account differs between portals.');
  }
  return { context, session };
}

export async function api(actor, base, path, method = 'GET', data) {
  const response = await actor.context.request.fetch(`${base}${path}`, {
    method,
    data,
    headers: { 'X-CSRF-TOKEN': actor.session.csrfToken },
  });
  if (!response.ok())
    throw new Error(
      `Fixture API ${method} ${path.replace(/invitations\/[^/]+/, 'invitations/[token]')} returned ${response.status()}.`,
    );
  return response.status() === 204 ? null : response.json();
}

export async function privateJson(path, value) {
  await writeFile(path, JSON.stringify(value, null, 2) + '\n', { mode: 0o600 });
  await chmod(path, 0o600);
}

export async function sessionDirectory(outputDirectory) {
  const root = resolve('.artifacts/browser-review');
  const directory = outputDirectory ? resolve(outputDirectory) : resolve(root, 'e2e');
  if (!directory.startsWith(root + sep))
    throw new Error('Browser state must stay in the ignored browser-review artifact directory.');
  await mkdir(directory, { recursive: true, mode: 0o700 });
  await chmod(directory, 0o700);
  return directory;
}
