import { openPopup } from '../readiness';
import { organizationOrigin, personnelOrigin } from '../environment';
import { expect, test } from '@playwright/test';
import { register, signOut } from '../identity';

test('explicit Personnel grants, pre-account drafts, queued autosave, application and revocation @smoke', async ({
  browser,
}) => {
  test.setTimeout(120_000);
  const administratorContext = await browser.newContext({ ignoreHTTPSErrors: true });
  const caseyContext = await browser.newContext({ ignoreHTTPSErrors: true });
  try {
    const stamp = Date.now();
    const administrator = await administratorContext.newPage();
    await administrator.goto(organizationOrigin);
    await register(administrator, `personnel-owner-${stamp}`);
    await administrator.getByLabel('Organization name', { exact: true }).fill(`Personnel ${stamp}`);
    await administrator.getByRole('button', { name: 'Create organization', exact: true }).click();
    await expect(
      administrator.getByRole('heading', { name: `Personnel ${stamp}`, exact: true }),
    ).toBeVisible();
    const organizationUrl = administrator.url();
    const slug = new URL(organizationUrl).pathname.split('/').at(-1)!;
    const peopleApi = `/api/organizations/${slug}/personnel/people`;
    expect((await administrator.request.get(peopleApi)).status()).toBe(403);

    const casey = await caseyContext.newPage();
    await casey.goto(personnelOrigin);
    await register(casey, `personnel-casey-${stamp}`);
    await expect(casey.getByRole('heading', { name: 'Personnel', exact: true })).toBeVisible();
    const email = `personnel-casey-${stamp}@example.test`;
    await administrator.getByRole('tab', { name: 'Membership', exact: true }).click();
    await administrator.getByLabel('Recipient email').fill(email);
    await administrator.getByRole('button', { name: 'Send invitation', exact: true }).click();
    const invitationLink = await administrator.getByLabel('Invitation link').inputValue();
    await casey.goto(invitationLink);
    await casey.getByRole('button', { name: 'Accept invitation', exact: true }).click();
    await expect(
      casey.getByRole('status').filter({ hasText: 'This invitation has already been accepted.' }),
    ).toBeVisible();
    await administrator.reload();
    await administrator.getByRole('tab', { name: 'Permissions', exact: true }).click();
    await administrator.getByRole('tab', { name: 'Direct grants', exact: true }).click();
    const manage = administrator.getByRole('checkbox', {
      name: `Manage people (includes viewing) for Foundation personnel-casey-${stamp}`,
      exact: true,
    });
    await manage.check();
    await expect(manage).toBeChecked();
    await expect(manage).toBeEnabled();
    await openPopup(
      administrator.getByRole('button', { name: 'Apps', exact: true, includeHidden: true }),
      administrator.getByRole('menu'),
    );
    const personnelLink = administrator.getByRole('menuitem', { name: 'Personnel', exact: true });
    await casey.goto((await personnelLink.getAttribute('href'))!);
    await administrator.keyboard.press('Escape');
    await casey.getByRole('button', { name: 'New person draft', exact: true }).click();
    const name = casey.getByLabel('Display name', { exact: true });
    const contact = casey.getByLabel('Contact email (optional)', { exact: true });
    await expect(name).toBeVisible();

    let release: () => void = () => {};
    let firstStarted: () => void = () => {};
    const first = new Promise<void>((resolve) => {
      firstStarted = resolve;
    });
    const gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    let held = false;
    await casey.route('**/api/organizations/**/personnel/people/*/draft', async (route) => {
      if (!held) {
        held = true;
        firstStarted();
        await gate;
      }
      await route.continue();
    });
    await name.fill('Riley initial');
    await first;
    await name.fill('Riley prepared');
    release();
    await expect(casey.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
    await casey.reload();
    await expect(name).toHaveValue('Riley prepared');
    await contact.fill('not finished');
    await expect(casey.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
    await casey.getByRole('button', { name: 'Apply profile', exact: true }).click();
    await expect(casey.getByRole('alert')).toContainText('valid contact email');
    await contact.fill('riley@example.test');
    await casey.getByRole('tab', { name: 'History', exact: true }).click();
    await expect(casey.getByRole('region', { name: 'Person history', exact: true })).toBeVisible();
    await casey.getByRole('tab', { name: 'Profile', exact: true }).click();
    await expect(contact).toHaveValue('riley@example.test');
    await expect(casey.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
    await casey.getByRole('button', { name: 'Apply profile', exact: true }).click();
    await expect(
      casey.getByRole('region', { name: 'Recorded profile', exact: true }),
    ).toContainText('Riley prepared');
    await expect(
      casey.getByText('Registered · No application account linked', { exact: true }),
    ).toBeVisible();
    await expect(casey.getByRole('status').filter({ hasText: 'Profile applied' })).toBeVisible();
    await expect(casey.getByRole('status').filter({ hasText: 'Draft saved' })).toHaveCount(0);
    await casey.reload();
    await expect(casey.getByRole('status').filter({ hasText: 'Profile applied' })).toBeVisible();
    await name.fill('Riley updated');
    await expect(casey.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
    await expect(casey.getByRole('status').filter({ hasText: 'Profile applied' })).toHaveCount(0);
    const personUrl = casey.url();
    expect((await administrator.request.get(peopleApi)).status()).toBe(403);

    await manage.uncheck();
    await expect(manage).not.toBeChecked();
    await expect(manage).toBeEnabled();
    const view = administrator.getByRole('checkbox', {
      name: `View people for Foundation personnel-casey-${stamp}`,
      exact: true,
    });
    await view.check();
    await expect(view).toBeEnabled();
    await casey.reload();
    await expect(name).toBeDisabled();
    await expect(casey.getByRole('button', { name: 'Apply profile', exact: true })).toHaveCount(0);
    await view.uncheck();
    await expect(view).toBeEnabled();
    await casey.goto(personUrl);
    await expect(casey.getByRole('alert')).toContainText('do not have access');
    await expect(name).toHaveCount(0);
    expect((await casey.request.get(peopleApi)).status()).toBe(403);
    await signOut(casey);
    await expect(
      casey.getByRole('link', { name: 'Sign in or create an account', exact: false }),
    ).toBeVisible();
  } finally {
    await caseyContext.close();
    await administratorContext.close();
  }
});
