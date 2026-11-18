import { organizationOrigin, personnelOrigin } from '../environment';
import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { register } from '../identity';

test('explicit account linking, separate authority, conflict protection, suspension and audited correction', async ({
  browser,
}) => {
  const adminContext = await browser.newContext({ ignoreHTTPSErrors: true });
  const memberContext = await browser.newContext({ ignoreHTTPSErrors: true });
  try {
    await mkdir('.artifacts/account-link', { recursive: true });
    const stamp = Date.now();
    const owner = await adminContext.newPage();
    const member = await memberContext.newPage();
    const name = `Linking ${stamp}`;
    const memberName = `link-member-${stamp}`;
    await owner.goto(organizationOrigin);
    await register(owner, `link-owner-${stamp}`);
    await owner.getByLabel('Organization name', { exact: true }).fill(name);
    await owner.getByRole('button', { name: 'Create organization', exact: true }).click();
    await expect(owner.getByRole('heading', { name, exact: true })).toBeVisible();
    const organizationUrl = owner.url();
    const slug = new URL(organizationUrl).pathname.split('/').at(-1)!;
    await owner.getByRole('tab', { name: 'Membership', exact: true }).click();
    await owner.getByLabel('Recipient email').fill(`${memberName}@example.test`);
    await owner.getByRole('button', { name: 'Send invitation', exact: true }).click();
    const invitation = await owner.getByLabel('Invitation link').inputValue();
    await member.goto(organizationOrigin);
    await register(member, memberName);
    await expect(
      member.getByRole('heading', { name: 'Your organizations', exact: true }),
    ).toBeVisible();
    await member.goto(invitation);
    await member.getByRole('button', { name: 'Accept invitation', exact: true }).click();
    await expect(
      member.getByText('This invitation has already been accepted.', { exact: true }),
    ).toBeVisible();
    const memberSession = await (await member.request.get('/api/session')).json();
    const ownerSession = await (await owner.request.get('/api/session')).json();
    await owner.reload();
    await owner.getByRole('tab', { name: 'Permissions', exact: true }).click();
    await owner.getByRole('tab', { name: 'Direct grants', exact: true }).click();
    const manage = owner.getByRole('checkbox', {
      name: `Manage people (includes viewing) for Foundation link-owner-${stamp}`,
      exact: true,
    });
    await manage.check();
    await expect(manage).toBeEnabled();

    const personnel = await adminContext.newPage();
    await personnel.goto(`${personnelOrigin}/organizations/${slug}/people`);
    await personnel.getByRole('button', { name: 'New person draft', exact: true }).click();
    await personnel.getByLabel('Display name', { exact: true }).fill('Riley Link');
    await personnel
      .getByLabel('Contact email (optional)', { exact: true })
      .fill(`${memberName}@example.test`);
    await expect(personnel.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
    await personnel.getByRole('button', { name: 'Apply profile', exact: true }).click();
    await expect(personnel.getByRole('heading', { name: 'Riley Link', exact: true })).toBeVisible();
    const personUrl = personnel.url();
    const personSlug = new URL(personUrl).pathname.split('/').at(-1)!;
    const root = `/api/organizations/${slug}/personnel/people`;
    const personPath = `${root}/${personSlug}`;
    await personnel.getByRole('tab', { name: 'Application account', exact: true }).click();
    const accountPanel = personnel.getByRole('region', {
      name: 'Application account',
      exact: true,
    });
    await expect(
      personnel.getByText('No application account linked', { exact: true }),
    ).toBeVisible();
    await expect(
      accountPanel.getByRole('button', { name: 'Link account', exact: true }),
    ).toHaveCount(0);
    expect((await personnel.request.get(`${root}/account-link-candidates`)).status()).toBe(403);
    const linkGrant = owner.getByRole('checkbox', {
      name: `Link Personnel accounts for Foundation link-owner-${stamp}`,
      exact: true,
    });
    await linkGrant.check();
    await expect(linkGrant).toBeEnabled();
    await personnel.reload();
    await personnel.getByRole('tab', { name: 'Application account', exact: true }).click();
    const memberInput = personnel.getByRole('combobox', {
      name: 'Organization member',
      exact: true,
    });
    const linkButton = accountPanel.getByRole('button', { name: 'Link account', exact: true });
    await expect(
      personnel.getByRole('button', { name: 'Try loading members again', exact: true }),
    ).toHaveCount(0);
    await memberInput.fill('No matching organization member');
    await expect(
      personnel.getByText(
        'No unlinked active members match. Invite the person through Organization if needed.',
        { exact: true },
      ),
    ).toBeVisible();
    await memberInput.press('Escape');
    await expect(personnel.getByRole('listbox')).toHaveCount(0);
    await expect(linkButton).toBeDisabled();
    await memberInput.fill(memberName);
    await personnel.getByRole('option', { name: new RegExp(memberName) }).click();
    await expect(memberInput).toHaveValue(new RegExp(memberName));
    await expect(linkButton).toBeEnabled();
    await personnel.getByRole('button', { name: 'Clear selection', exact: true }).click();
    await expect(memberInput).toHaveValue('');
    await memberInput.press('Escape');
    await expect(personnel.getByRole('listbox')).toHaveCount(0);
    await expect(linkButton).toBeDisabled();
    await memberInput.fill(memberName);
    await expect(personnel.getByRole('option', { name: new RegExp(memberName) })).toBeVisible();
    await memberInput.press('ArrowDown');
    await memberInput.press('Enter');
    await expect(linkButton).toBeEnabled();
    // Typing another query must invalidate the old choice rather than link that account.
    await memberInput.fill('Another unselected name');
    await memberInput.press('Escape');
    await expect(personnel.getByRole('listbox')).toHaveCount(0);
    await expect(linkButton).toBeDisabled();
    await memberInput.fill(memberName);
    await expect(personnel.getByRole('option', { name: new RegExp(memberName) })).toBeVisible();
    await personnel.setViewportSize({ width: 320, height: 740 });
    const menu = personnel.getByRole('listbox');
    await expect
      .poll(async () => {
        const bounds = await menu.boundingBox();
        return bounds ? bounds.x >= 0 && bounds.x + bounds.width <= 320 : false;
      })
      .toBe(true);
    await personnel.screenshot({ path: '.artifacts/account-link/member-autocomplete-mobile.png' });
    await personnel.getByRole('option', { name: new RegExp(memberName) }).click();
    await personnel.setViewportSize({ width: 1280, height: 900 });
    await personnel.screenshot({
      path: '.artifacts/account-link/select-member-desktop.png',
      fullPage: true,
    });
    await accountPanel.getByRole('button', { name: 'Link account', exact: true }).click();
    const confirm = personnel.getByRole('alertdialog', {
      name: 'Confirm account link',
      exact: true,
    });
    await expect(confirm).toContainText(`Foundation ${memberName}`);
    await confirm.getByRole('button', { name: 'Cancel', exact: true }).click();
    await expect(confirm).toHaveCount(0);
    expect((await (await personnel.request.get(personPath)).json()).linkedAccount).toBeNull();
    await accountPanel.getByRole('button', { name: 'Link account', exact: true }).click();
    await confirm.getByRole('button', { name: 'Link account', exact: true }).click();
    await expect(
      personnel.getByRole('status').filter({ hasText: 'Account association updated.' }),
    ).toBeVisible();
    await expect(personnel.getByText('Active organization member', { exact: true })).toBeVisible();
    let detail = await (await personnel.request.get(personPath)).json();
    expect(detail.linkedAccount.userId).toBe(memberSession.user.id);
    expect((await member.request.get(root)).status()).toBe(403);
    const duplicate = await personnel.request.post(root, {
      headers: { 'X-CSRF-TOKEN': ownerSession.csrfToken },
      data: { displayName: 'Duplicate', contactEmail: null },
    });
    expect(duplicate.ok()).toBe(true);
    const otherPerson = await duplicate.json();
    const conflict = await personnel.request.put(`${root}/${otherPerson.slug}/account`, {
      headers: { 'X-CSRF-TOKEN': ownerSession.csrfToken },
      data: { userId: memberSession.user.id, expectedVersion: otherPerson.version },
    });
    expect(conflict.status()).toBe(409);
    expect((await conflict.json()).type).toBe(
      'urn:umbrine:problem:personnel.account.already-linked',
    );

    await owner.getByRole('tab', { name: 'Membership', exact: true }).click();
    const row = owner.locator('.member').filter({ hasText: memberName });
    await row.getByRole('button', { name: 'Suspend', exact: true }).click();
    await owner
      .getByRole('alertdialog', { name: 'Suspend membership?' })
      .getByRole('button', { name: 'Suspend', exact: true })
      .click();
    await expect(row.getByText('Suspended', { exact: true })).toBeVisible();
    await personnel.reload();
    await personnel.getByRole('tab', { name: 'Application account', exact: true }).click();
    await expect(
      personnel.getByText('Membership inactive or unavailable', { exact: true }),
    ).toBeVisible();
    await personnel.setViewportSize({ width: 320, height: 740 });
    expect(await personnel.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
      true,
    );
    await accountPanel.getByRole('button', { name: 'Unlink account', exact: true }).click();
    const unlink = personnel.getByRole('alertdialog', {
      name: 'Remove account link?',
      exact: true,
    });
    await expect(
      unlink.getByRole('button', { name: 'Unlink account', exact: true }),
    ).toBeDisabled();
    await unlink.getByLabel('Reason for unlinking').fill('Correcting a mistaken association');
    await expect(unlink.getByRole('button', { name: 'Unlink account', exact: true })).toBeEnabled();
    await personnel.screenshot({ path: '.artifacts/account-link/unlink-mobile.png' });
    await unlink.getByRole('button', { name: 'Unlink account', exact: true }).click();
    await expect(
      personnel.getByText('No application account linked', { exact: true }),
    ).toBeVisible();
    const candidates = await (
      await personnel.request.get(`${root}/account-link-candidates`)
    ).json();
    expect(
      candidates.some(
        (candidate: { userId: string }) => candidate.userId === memberSession.user.id,
      ),
    ).toBe(false);
    await personnel.getByRole('tab', { name: 'History', exact: true }).click();
    await expect(personnel.getByText('Application account linked', { exact: true })).toBeVisible();
    await expect(
      personnel.getByText('Application account unlinked', { exact: true }),
    ).toBeVisible();
    await expect(
      personnel.getByText('Correcting a mistaken association', { exact: true }),
    ).toBeVisible();
    await personnel.getByRole('tab', { name: 'Profile', exact: true }).click();
    await personnel.getByLabel('Display name', { exact: true }).fill('Riley Corrected');
    await expect(personnel.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
    await personnel.getByRole('button', { name: 'Apply profile', exact: true }).click();
    await expect(
      personnel.getByRole('heading', { name: 'Riley Corrected', exact: true }),
    ).toBeVisible();
    detail = await (await personnel.request.get(personPath)).json();
    expect(detail.linkedAccount).toBeNull();
  } finally {
    await Promise.allSettled([memberContext.close(), adminContext.close()]);
  }
});
