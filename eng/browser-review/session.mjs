import { AssertionError } from 'node:assert';
import { mkdir, writeFile, chmod } from 'node:fs/promises';
import { dirname, resolve, sep } from 'node:path';
import { inspect } from 'node:util';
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
  const client = await request.newContext();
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
  const context = await browser.newContext();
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

/** A fixture API failure whose message names only the method, redacted path and outcome. */
export class FixtureApiError extends Error {
  name = 'FixtureApiError';
}

export async function api(actor, base, path, method = 'GET', data) {
  const request = `${method} ${path.replace(/invitations\/[^/]+/, 'invitations/[token]')}`;
  let response;
  try {
    response = await actor.context.request.fetch(`${base}${path}`, {
      method,
      data,
      headers: { 'X-CSRF-TOKEN': actor.session.csrfToken },
    });
  } catch (error) {
    // Playwright appends the request call log, including credential headers, to the message.
    throw new FixtureApiError(`Fixture API ${request} failed before a response.`, {
      cause: error,
    });
  }

  if (!response.ok())
    throw new FixtureApiError(`Fixture API ${request} returned ${response.status()}.`);
  return response.status() === 204 ? null : response.json();
}

/**
 * Records a fixture failure in a private file and prints only text that cannot carry request
 * credentials: fixture API outcomes and messages the harness authored for its own assertions.
 * Browser and request errors can embed cookies, CSRF headers or form values.
 */
export async function reportFailure(file, phase, error, summary) {
  await mkdir(dirname(file), { recursive: true, mode: 0o700 });
  await privateJson(file, { phase, error: inspect(error) });
  const authored =
    error instanceof FixtureApiError ||
    (error instanceof AssertionError && !error.generatedMessage);
  console.error(authored ? error.message : summary);
  process.exitCode = 1;
}

export async function privateJson(path, value) {
  await writeFile(path, JSON.stringify(value, null, 2) + '\n', { mode: 0o600 });
  await chmod(path, 0o600);
}

export async function sessionDirectory(outputDirectory) {
  const root = resolve(process.env.UMBRINE_E2E_PRIVATE_DIR ?? '.artifacts/browser-review');
  const directory = outputDirectory ? resolve(outputDirectory) : resolve(root, 'e2e');
  if (!directory.startsWith(root + sep))
    throw new Error('Browser state must stay in the configured private session directory.');
  await mkdir(directory, { recursive: true, mode: 0o700 });
  await chmod(directory, 0o700);
  return directory;
}
