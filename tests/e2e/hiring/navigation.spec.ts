import type { components } from '../../../packages/api-client/src/generated/api';
import { hiringOrigin } from '../environment';
import { expect, test } from '../fixtures';
import { register } from '../identity';
import { createOrganization } from '../organizations';
import { expectScreen, openPopup } from '../readiness';

test('Hiring navigation shows routes available to a scoped member on mobile', async ({
  page,
  context,
}) => {
  await page.goto('/');
  await register(page, 'scoped-hiring-' + Date.now());
  const slug = await createOrganization(page, 'Scoped Hiring workspace');
  const root = hiringOrigin + '/organizations/' + slug;
  const hiring = await context.newPage();
  await hiring.setViewportSize({ width: 390, height: 844 });
  await hiring.goto(root);
  await expectScreen(
    hiring,
    root + '/interviews',
    hiring.getByRole('heading', { name: 'Interviews', exact: true }),
  );
  const toggle = hiring.getByRole('button', {
    name: 'Open navigation',
    exact: true,
    includeHidden: true,
  });
  const menu = hiring.getByRole('navigation', { name: 'Hiring', exact: true });
  await openPopup(toggle, hiring.getByRole('dialog'));
  await expect(menu.getByRole('link')).toHaveText(['Interviews']);

  const session = await page.request.get('/api/session');
  await expect(session).toBeOK();
  const account = (await session.json()) as components['schemas']['SessionResponse'];
  await expect(
    await page.request.put('/api/organizations/' + slug + '/business-grants/' + account.user.id, {
      headers: { 'X-CSRF-TOKEN': account.csrfToken },
      data: { permission: 'hiring.candidates.view', isGranted: true, expectedVersion: 0 },
    }),
  ).toBeOK();

  await hiring.goto(root);
  await expectScreen(
    hiring,
    root + '/candidates',
    hiring.getByRole('heading', { name: 'Candidates', exact: true }),
  );
  await openPopup(toggle, hiring.getByRole('dialog'));
  await expect(menu.getByRole('link')).toHaveText(['Candidates', 'Interviews']);
});
