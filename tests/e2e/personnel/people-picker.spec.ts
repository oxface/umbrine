import { organizationOrigin, personnelOrigin } from '../environment';
import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { register } from '../identity';

test('people pickers distinguish actual relationships, filter configured roles and preserve explicit selection', async ({
  browser,
}) => {
  const ownerContext = await browser.newContext({ ignoreHTTPSErrors: true });
  const hrContext = await browser.newContext({ ignoreHTTPSErrors: true });
  try {
    const stamp = Date.now();
    const owner = await ownerContext.newPage();
    const hr = await hrContext.newPage();
    const hrUsername = `picker-hr-${stamp}`;
    await owner.goto(organizationOrigin);
    await register(owner, `picker-owner-${stamp}`);
    await owner.getByLabel('Organization name', { exact: true }).fill(`Connections ${stamp}`);
    await owner.getByRole('button', { name: 'Create organization', exact: true }).click();
    await expect(
      owner.getByRole('heading', { name: `Connections ${stamp}`, exact: true }),
    ).toBeVisible();
    const slug = new URL(owner.url()).pathname.split('/').at(-1)!;
    const root = `/api/organizations/${slug}`;
    const session = await (await owner.request.get('/api/session')).json();
    const headers = { 'X-CSRF-TOKEN': session.csrfToken };
    await hr.goto(organizationOrigin);
    await register(hr, hrUsername);
    await expect(
      hr.getByRole('heading', { name: 'Your organizations', exact: true }),
    ).toBeVisible();
    const recipient = await (await hr.request.get('/api/session')).json();
    const invitation = await owner.request.post(`${root}/invitations`, {
      headers,
      data: { email: `${hrUsername}@example.test` },
    });
    expect(invitation.ok()).toBe(true);
    const { token } = await invitation.json();
    const accepted = await hr.request.post(`/api/invitations/${token}/accept`, {
      headers: { 'X-CSRF-TOKEN': recipient.csrfToken },
    });
    expect(accepted.ok()).toBe(true);
    for (const permission of [
      'personnel.people.manage',
      'personnel.people.assign-hr',
      'personnel.people.link-accounts',
    ]) {
      expect(
        (
          await owner.request.put(`${root}/business-grants/${session.user.id}`, {
            headers,
            data: { permission, isGranted: true, expectedVersion: 0 },
          })
        ).ok(),
      ).toBe(true);
    }
    const roleResponse = await owner.request.post(`${root}/business-roles`, {
      headers,
      data: { name: 'Talent operations', permissions: [] },
    });
    expect(roleResponse.ok()).toBe(true);
    const role = await roleResponse.json();
    expect(
      (
        await owner.request.put(
          `${root}/business-roles/${role.slug}/members/${recipient.user.id}`,
          { headers, data: { isAssigned: true, expectedVersion: 0 } },
        )
      ).ok(),
    ).toBe(true);
    const people = `${root}/personnel/people`;
    const ownResponse = await owner.request.post(people, {
      headers,
      data: { displayName: 'Coordinator', contactEmail: null },
    });
    expect(ownResponse.ok()).toBe(true);
    let own = await ownResponse.json();
    const linked = await owner.request.put(`${people}/${own.slug}/account`, {
      headers,
      data: { userId: session.user.id, expectedVersion: own.version },
    });
    expect(linked.ok()).toBe(true);
    own = await linked.json();
    const responsible = await owner.request.put(`${people}/${own.slug}/responsible-hr`, {
      headers,
      data: { userId: recipient.user.id, isAssigned: true, expectedVersion: own.version },
    });
    expect(responsible.ok()).toBe(true);
    own = await responsible.json();
    const targetResponse = await owner.request.post(people, {
      headers,
      data: { displayName: 'Riley', contactEmail: null },
    });
    expect(targetResponse.ok()).toBe(true);
    const target = await targetResponse.json();
    const personnel = await ownerContext.newPage();
    await personnel.goto(`${personnelOrigin}/organizations/${slug}/people/${target.slug}`);
    await personnel.getByRole('tab', { name: 'Responsible HR', exact: true }).click();
    const panel = personnel.getByRole('region', { name: 'Responsible HR', exact: true });
    await panel.getByRole('button', { name: 'Assign responsible HR', exact: true }).click();
    const assignment = personnel.getByRole('dialog', {
      name: 'Assign responsible HR',
      exact: true,
    });
    const filter = assignment.getByRole('combobox', { name: 'Filter by role', exact: true });
    const picker = assignment.getByRole('combobox', { name: 'Responsible HR member', exact: true });
    const assign = assignment.getByRole('button', { name: 'Assign responsible HR', exact: true });
    await filter.click();
    await personnel.getByRole('option', { name: 'Talent operations', exact: true }).click();
    await assignment.getByRole('checkbox', { name: 'Connected to me', exact: true }).check();
    await personnel.setViewportSize({ width: 320, height: 740 });
    await picker.click();
    const option = personnel.getByRole('option', { name: new RegExp(hrUsername) });
    await expect(option).toContainText('Your responsible HR');
    await expect(option).toContainText('Suggested');
    await expect(option).toContainText('Talent operations');
    await expect(personnel.getByRole('option')).toHaveCount(1);
    await expect
      .poll(async () => {
        const bounds = await personnel.getByRole('listbox').boundingBox();
        return bounds ? bounds.x >= 0 && bounds.x + bounds.width <= 320 : false;
      })
      .toBe(true);
    await mkdir('.artifacts/people-picker', { recursive: true });
    await personnel.screenshot({ path: '.artifacts/people-picker/connected-mobile.png' });
    await option.click();
    await expect(assign).toBeEnabled();
    await filter.click();
    await personnel.getByRole('option', { name: 'All roles', exact: true }).click();
    await expect(assign).toBeDisabled();
    await expect(picker).toHaveValue('');
    await picker.fill(hrUsername);
    await personnel.getByRole('option', { name: new RegExp(hrUsername) }).click();
    await assign.click();
    await expect(panel.getByRole('status')).toContainText('HR responsibility updated.');
    await expect(
      panel.getByRole('button', {
        name: `Remove Foundation ${hrUsername} as responsible HR`,
        exact: true,
      }),
    ).toBeEnabled();
    await panel
      .getByRole('button', {
        name: `Remove Foundation ${hrUsername} as responsible HR`,
        exact: true,
      })
      .click();
    await expect(panel.getByText('No responsible HR assigned.', { exact: true })).toBeVisible();
    // A role is a useful filter, but does not manufacture a personal relationship.
    expect(
      (
        await owner.request.put(`${people}/${own.slug}/responsible-hr`, {
          headers,
          data: { userId: recipient.user.id, isAssigned: false, expectedVersion: own.version },
        })
      ).ok(),
    ).toBe(true);
    await personnel.reload();
    await personnel.getByRole('tab', { name: 'Responsible HR', exact: true }).click();
    await panel.getByRole('button', { name: 'Assign responsible HR', exact: true }).click();
    await assignment.getByRole('checkbox', { name: 'Connected to me', exact: true }).check();
    await picker.fill(hrUsername);
    await expect(
      personnel.getByText('No unassigned active members match.', { exact: true }),
    ).toBeVisible();
    await picker.press('Escape');
    await expect(assign).toBeDisabled();
    await assignment.getByRole('checkbox', { name: 'Connected to me', exact: true }).uncheck();
    await picker.fill(hrUsername);
    await expect(option).toBeVisible();
    await expect(option).not.toContainText('Your responsible HR');
    await expect(option).not.toContainText('Suggested');
    // Neither role membership nor an HR relationship grants this recipient Personnel access.
    expect((await hr.request.get(people)).status()).toBe(403);
  } finally {
    await Promise.allSettled([hrContext.close(), ownerContext.close()]);
  }
});
