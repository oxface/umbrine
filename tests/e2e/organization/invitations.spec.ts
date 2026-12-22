import { createOrganization } from '../organizations';
import { expectScreen } from '../readiness';
import { organizationOrigin } from '../environment';
import { newAppContext, expect, test } from '../fixtures';
import { register, submitRegistration } from '../identity';
import { readMail } from '../mail';

test('personal invitation, wrong account, suspension and separate readmission', async ({
  browser,
}) => {
  test.slow();
  const stamp = Date.now();
  const adminContext = await newAppContext(browser);
  const recipientContext = await newAppContext(browser);
  const wrongContext = await newAppContext(browser);
  try {
    const admin = await adminContext.newPage();
    await admin.goto(`${organizationOrigin}/`);
    await register(admin, `admin-${stamp}`);
    await admin.getByRole('heading', { name: 'Your organizations', exact: true }).waitFor();
    const name = `Invitation studio ${stamp}`;
    await createOrganization(admin, name);
    const organizationUrl = admin.url();
    await admin.getByRole('tab', { name: 'Membership', exact: true }).click();
    const founder = admin.locator('.member').filter({ hasText: 'admin-' + stamp });
    await expect(founder.getByRole('button', { name: 'Suspend', exact: true })).toBeDisabled();
    await expect(
      founder.getByRole('button', { name: 'Schedule suspension', exact: true }),
    ).toBeDisabled();
    await expect(
      founder.getByText(/Grant technical administration to another active member/),
    ).toBeVisible();
    const email = `recipient-${stamp}@example.test`;
    await admin.getByLabel('Recipient email').fill(email);
    await admin.getByRole('button', { name: 'Send invitation', exact: true }).click();
    const invitationLink = admin.getByLabel('Invitation link', { exact: true });
    await expect(invitationLink).toBeVisible();
    await expect(admin.getByText('Invitation email queued.', { exact: false })).toBeVisible();
    const emailMessage = await readMail(admin, email, /Your Umbrine organization invitation/);
    expect(emailMessage.Text).toContain(name);
    const link = emailMessage.Text.match(/https:\/\/[^\s<>"]+\/invitations\/[0-9a-f]{64}/u)?.[0];
    expect(link, 'The invitation email must link to the configured portal').toBeTruthy();
    expect(new URL(link!).origin).toBe(organizationOrigin);
    await expect(invitationLink).toHaveValue(link!);
    await expect(
      admin
        .getByRole('region', { name: 'Invitations', exact: true })
        .getByText(email, { exact: true }),
    ).toBeVisible();

    const wrong = await wrongContext.newPage();
    await wrong.goto(link!);
    await register(wrong, `wrong-${stamp}`);
    await expect(
      wrong.getByRole('heading', { name: 'Invitation unavailable', exact: true }),
    ).toBeVisible();
    await expect(wrong.getByRole('button', { name: 'Accept invitation' })).toHaveCount(0);

    const recipient = await recipientContext.newPage();
    await recipient.goto(link!);
    await register(recipient, `recipient-${stamp}`, email);
    await expect(
      recipient.getByRole('heading', { name: `Join ${name}`, exact: true }),
    ).toBeVisible();
    expect(
      await recipient.evaluate(
        async () => (await (await fetch('/api/organizations')).json()).length,
      ),
    ).toBe(0);
    await recipient.getByRole('button', { name: 'Accept invitation', exact: true }).click();
    await expect(
      recipient.getByText('This invitation has already been accepted.', { exact: true }),
    ).toBeVisible();
    await recipient.getByRole('link', { name: 'Open organization', exact: true }).click();
    await expectScreen(
      recipient,
      organizationUrl,
      recipient.getByRole('heading', { name: name, exact: true }),
    );
    await expect(recipient.getByRole('heading', { name, exact: true })).toBeVisible();
    await expect(recipient.getByRole('heading', { name: 'Invitations', exact: true })).toHaveCount(
      0,
    );
    await recipient.goto(link!);
    await expect(
      recipient.getByRole('link', { name: 'Open organization', exact: true }),
    ).toBeVisible();

    await admin.reload();
    await admin.getByRole('tab', { name: 'History', exact: true }).click();
    await expect(admin.getByText('Invitation accepted', { exact: true })).toBeVisible();
    await admin.getByRole('tab', { name: 'Membership', exact: true }).click();
    const member = admin.locator('.member').filter({ hasText: `recipient-${stamp}` });
    await member.getByRole('button', { name: 'Suspend', exact: true }).click();
    await admin
      .getByRole('alertdialog', { name: 'Suspend membership?' })
      .getByRole('button', { name: 'Suspend', exact: true })
      .click();
    await expect(member.getByText('Suspended', { exact: true })).toBeVisible();
    await recipient.goto(link!);
    await expect(recipient.getByText(/Your membership is currently inactive/)).toBeVisible();
    await expect(
      recipient.getByRole('link', { name: 'Open organization', exact: true }),
    ).toHaveCount(0);
    const denied = await recipient.request.get(
      organizationUrl.replace('/organizations/', '/api/organizations/'),
    );
    expect(denied.status()).toBe(403);

    await member.getByRole('button', { name: 'Readmit member', exact: true }).click();
    const readmission = admin.getByRole('dialog', { name: 'Readmit member', exact: true });
    const confirm = readmission.getByRole('button', { name: 'Readmit member', exact: true });
    await expect(confirm).toBeDisabled();
    await readmission
      .getByLabel('Reason for readmission', { exact: true })
      .fill('Returning after leave');
    await confirm.click();
    await expect(readmission).toBeHidden();
    await expect(member.getByText('Member', { exact: true })).toBeVisible();
    await admin.getByRole('tab', { name: 'History', exact: true }).click();
    await expect(admin.getByText('Membership readmitted', { exact: true })).toBeVisible();
    await expect(admin.getByText(/Returning after leave/)).toBeVisible();
    await admin.getByRole('tab', { name: 'Membership', exact: true }).click();

    await recipient.goto(link!);
    await recipient.getByRole('link', { name: 'Open organization', exact: true }).click();
    await expectScreen(
      recipient,
      organizationUrl,
      recipient.getByRole('heading', { name: name, exact: true }),
    );
    await expect(recipient.getByRole('heading', { name: 'Invitations', exact: true })).toHaveCount(
      0,
    );

    await admin.getByLabel('Recipient email').fill(`revoked-${stamp}@example.test`);
    await admin.getByRole('button', { name: 'Send invitation', exact: true }).click();
    const pending = admin
      .getByRole('listitem')
      .filter({ has: admin.getByText(`revoked-${stamp}@example.test`, { exact: true }) });
    await pending.getByRole('button', { name: 'Revoke invitation', exact: true }).click();
    await expect(pending.getByText('Revoked', { exact: true })).toBeVisible();

    async function grantAuthority(label: string) {
      await member.getByRole('button', { name: label, exact: true }).click();
      const decision = admin.getByRole('alertdialog', { name: 'Change administrative authority?' });
      await decision.getByRole('button', { name: label, exact: true }).click();
      await expect(decision).toBeHidden();
    }

    await grantAuthority('Grant technical administration');
    await expect(member.getByText('Administrator', { exact: true })).toBeVisible();
    await recipient.reload();
    await recipient.getByRole('tab', { name: 'Membership', exact: true }).click();
    await expect(
      recipient.getByRole('heading', { name: 'Invitations', exact: true }),
    ).toBeVisible();
    await expect(recipient.getByRole('tab', { name: 'Permissions', exact: true })).toHaveCount(0);
    await expect(
      recipient.getByRole('button', {
        name: 'Grant business permission grant authority',
        exact: true,
      }),
    ).toHaveCount(0);
    await expect(founder.getByRole('button', { name: 'Suspend', exact: true })).toBeDisabled();

    await grantAuthority('Grant business permission grant authority');
    await expect(member.getByText('Business grant authority', { exact: true })).toBeVisible();
    await founder.getByRole('button', { name: 'Suspend', exact: true }).click();
    await admin
      .getByRole('alertdialog', { name: 'Suspend membership?' })
      .getByRole('button', { name: 'Suspend', exact: true })
      .click();
    await expect(
      admin.getByRole('heading', { name: 'Your organizations', exact: true }),
    ).toBeVisible();
    await recipient.reload();
    await recipient.getByRole('tab', { name: 'History', exact: true }).click();
    await expect(
      recipient.getByText('Technical administration changed', { exact: true }),
    ).toBeVisible();
    await expect(
      recipient.getByText('Business permission grant authority changed', { exact: true }),
    ).toBeVisible();
  } finally {
    await Promise.allSettled([
      adminContext.close(),
      recipientContext.close(),
      wrongContext.close(),
    ]);
  }
});

test('a registration that has not proven its mailbox cannot claim an invitation', async ({
  browser,
}) => {
  const stamp = Date.now();
  const adminContext = await newAppContext(browser);
  const claimantContext = await newAppContext(browser);
  try {
    const admin = await adminContext.newPage();
    await admin.goto(`${organizationOrigin}/`);
    await register(admin, `claim-admin-${stamp}`);
    await admin.getByRole('heading', { name: 'Your organizations', exact: true }).waitFor();
    await createOrganization(admin, `Unverified claim ${stamp}`);
    await admin.getByRole('tab', { name: 'Membership', exact: true }).click();
    const email = `claimed-${stamp}@example.test`;
    await admin.getByLabel('Recipient email').fill(email);
    await admin.getByRole('button', { name: 'Send invitation', exact: true }).click();
    const invitationLink = admin.getByLabel('Invitation link', { exact: true });
    await expect(invitationLink).toBeVisible();
    const link = await invitationLink.inputValue();

    // Holding the link and registering the invited address is not proof of the mailbox.
    const claimant = await claimantContext.newPage();
    await claimant.goto(link);
    await submitRegistration(claimant, `claimant-${stamp}`, email);
    await claimant.goto(link);
    // Keycloak issued no session without mailbox proof, so the invitation asks for sign-in again.
    await expect(
      claimant
        .getByRole('link', { name: 'Sign in or create an account' })
        .or(claimant.getByRole('heading', { name: 'Sign in to your account' })),
    ).toBeVisible();
    await expect(claimant.getByRole('button', { name: 'Accept invitation' })).toHaveCount(0);
    expect((await claimant.request.get(`${organizationOrigin}/api/session`)).ok()).toBe(false);
  } finally {
    await Promise.allSettled([adminContext.close(), claimantContext.close()]);
  }
});

test('invitation history is paged and older invitations stay reachable', async ({ browser }) => {
  const stamp = Date.now();
  const context = await newAppContext(browser);
  try {
    const admin = await context.newPage();
    await admin.goto(`${organizationOrigin}/`);
    await register(admin, `history-admin-${stamp}`);
    await admin.getByRole('heading', { name: 'Your organizations', exact: true }).waitFor();
    const slug = await createOrganization(admin, `Invitation history ${stamp}`);
    const session = (await (
      await admin.request.get(`${organizationOrigin}/api/session`)
    ).json()) as {
      csrfToken: string;
    };
    const email = (index: number) => `history-${index}-${stamp}@example.test`;
    for (let index = 0; index < 11; index++) {
      const response = await admin.request.post(
        `${organizationOrigin}/api/organizations/${slug}/invitations`,
        { headers: { 'X-CSRF-TOKEN': session.csrfToken }, data: { email: email(index) } },
      );
      expect(response.ok(), `Create invitation ${index}`).toBe(true);
    }

    await admin.reload();
    await admin.getByRole('tab', { name: 'Membership', exact: true }).click();
    const region = admin.getByRole('region', { name: 'Invitations', exact: true });
    await expect(region.getByText('1–10 of 11', { exact: true })).toBeVisible();
    await expect(region.getByText(email(10), { exact: true })).toBeVisible();
    await expect(region.getByText(email(0), { exact: true })).toHaveCount(0);

    await region.getByRole('button', { name: 'Next', exact: true }).click();
    await expect(region.getByText('11–11 of 11', { exact: true })).toBeVisible();
    await expect(region.getByText(email(0), { exact: true })).toBeVisible();
    await expect(region.getByText(email(10), { exact: true })).toHaveCount(0);

    await region.getByRole('button', { name: 'Previous', exact: true }).click();
    await expect(region.getByText(email(10), { exact: true })).toBeVisible();
  } finally {
    await context.close();
  }
});
