import { openPopup } from '../readiness';
import {
  organizationOrigin,
  personnelOrigin,
  hiringOrigin,
  growthOrigin,
  projectsOrigin,
} from '../environment';
import { expect, test } from '../fixtures';
import { register, signOut } from '../identity';

test('Keycloak SSO restores a customer session through each portal without another credential prompt @smoke', async ({
  page,
  context,
}) => {
  await page.goto('/');
  await register(page, `sso-${Date.now()}`);
  await expect(
    page.getByRole('heading', { name: 'Your organizations', exact: true }),
  ).toBeVisible();
  const initial = await (await page.request.get('/api/session')).json();

  for (const [origin, heading, application] of [
    [personnelOrigin, 'Personnel', 'Personnel'],
    [hiringOrigin, 'Hiring', 'Hiring'],
    [growthOrigin, 'Growth', 'Growth'],
    [projectsOrigin, 'Projects', 'Projects'],
    [organizationOrigin, 'Your organizations', 'Organization'],
  ]) {
    // Ports share host cookies. Remove only Umbrine cookies and retain the IdP session,
    // so this proves an OIDC round trip rather than accidental application-cookie reuse.
    await context.clearCookies({ name: /^__Host-umbrine/ });
    expect((await context.cookies()).some((cookie) => cookie.name === 'KEYCLOAK_IDENTITY')).toBe(
      true,
    );
    await page.goto(origin);
    expect((await page.request.get('/api/session')).status()).toBe(401);
    const challenge = page.waitForRequest((request) =>
      request.url().includes('/protocol/openid-connect/auth?'),
    );
    const callback = page.waitForResponse((response) =>
      response.url().startsWith(`${origin}/signin-oidc`),
    );
    await page.getByRole('link', { name: 'Sign in or create an account' }).click();
    const authorization = new URL((await challenge).url());
    // Native OIDC uses pushed authorization when the provider advertises PAR.
    // In that case the browser carries an opaque request URI, not redirect/PKCE parameters.
    if (authorization.searchParams.has('request_uri')) {
      expect(authorization.searchParams.get('request_uri')).toMatch(
        /^urn:ietf:params:oauth:request_uri:/,
      );
    } else {
      expect(authorization.searchParams.get('redirect_uri')).toBe(`${origin}/signin-oidc`);
      expect(authorization.searchParams.get('code_challenge_method')).toBe('S256');
    }
    expect((await callback).status()).toBe(302);
    await expect(page.getByRole('heading', { name: heading, exact: true })).toBeVisible();
    const restored = await (await page.request.get('/api/session')).json();
    expect(restored.user.id).toBe(initial.user.id);
    expect((await context.cookies()).some((cookie) => cookie.name === '__Host-umbrine')).toBe(true);
    await openPopup(
      page.getByRole('button', { name: 'Apps', exact: true, includeHidden: true }),
      page.getByRole('menu'),
    );
    for (const [label, destination] of [
      ['Organization', organizationOrigin],
      ['Personnel', personnelOrigin],
      ['Growth', growthOrigin],
      ['Projects', projectsOrigin],
      ['Hiring', hiringOrigin],
    ]) {
      const item = page.getByRole('menuitem', { name: new RegExp(`^${label}\\b`) });
      await expect(item).toHaveAttribute('href', `${destination}/`);
      if (label === application) await expect(item).toHaveAttribute('aria-current', 'page');
      else await expect(item).not.toHaveAttribute('aria-current', 'page');
    }
    if (application === 'Organization') {
      // Keep the closing Apps menu mounted while the Account menu opens below.
      await page.addStyleTag({
        content:
          '[role="menu"][data-ending-style] { animation-duration: 2s !important; transition-duration: 2s !important; }',
      });
    }
    await page.keyboard.press('Escape');
  }

  await expect(page.getByRole('menu', { name: 'Apps', exact: true })).toHaveAttribute(
    'data-closed',
    '',
  );
  const signedIn = await page.request.get('/api/session');
  expect(signedIn.status()).toBe(200);
  const retained = (await context.cookies()).find((cookie) => cookie.name === '__Host-umbrine');
  if (!retained) throw new Error('The signed-in browser holds no application cookie.');
  await signOut(page);
  await expect(page.getByRole('link', { name: 'Sign in or create an account' })).toBeVisible();
  // Logout ends the server-side session: a copy of the cookie taken before it no longer works.
  await context.addCookies([retained]);
  expect((await page.request.get('/api/session')).status()).toBe(401);
  await context.clearCookies({ name: '__Host-umbrine' });
  await page.goto(personnelOrigin);
  await page.getByRole('link', { name: 'Sign in or create an account' }).click();
  await expect(page.locator('#username')).toBeVisible();
  await expect(page.locator('#password')).toBeVisible();
});
