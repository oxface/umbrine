import type { components } from '../../../packages/api-client/src/generated/api';
import { operatorOrigin, organizationOrigin } from '../environment';
import { expect, newAppContext, test, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { expectSaved, expectScreen } from '../readiness';
import { fundOrganization, signInWorkforce } from '../workforce';

type Schema = components['schemas'];

async function approveScope(page: Page) {
  const dialog = page.getByRole('dialog', { name: 'Approve support session', exact: true });
  await dialog.getByRole('combobox', { name: 'Effective member', exact: true }).fill('Casey');
  await page.getByRole('option', { name: 'Casey Morgan', exact: true }).click();
  await dialog
    .getByRole('combobox', { name: 'Published Handbook page', exact: true })
    .fill('Expense');
  await page.getByRole('option', { name: 'Expense policy', exact: true }).click();
  return dialog;
}

test('Operator manages a demo, inspects inference outcomes, and opens a customer-approved support page', async ({
  browser,
  page,
}, testInfo) => {
  test.setTimeout(180_000);
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto('/');
  const stamp = Date.now().toString(36);
  const username = `operator-customer-${stamp}`;
  await register(page, username, `${username}@example.test`, { first: 'Casey', last: 'Morgan' });
  await page.getByRole('checkbox', { name: 'Create as a demo organization', exact: true }).check();
  const slug = await createOrganization(page, 'Harbor Studio Demo');
  const org = `/api/organizations/${slug}`;
  const sessionResponse = await page.request.get('/api/session');
  await expect(sessionResponse).toBeOK();
  const session: Schema['SessionResponse'] = await sessionResponse.json();
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const post = (path: string, data?: unknown) =>
    page.request.post(`${org}${path}`, { headers, data });
  const calendar = await page.request.get(`${org}/working-calendar`);
  await expect(calendar).toBeOK();
  const samples: Schema['WorkingCalendar'] = await calendar.json();
  expect(samples.holidays.map((holiday) => holiday.name)).toContain('Sample company holiday');

  for (const permission of [
    'projects.expert-requests.manage',
    'handbook.pages.manage-drafts',
    'handbook.pages.publish',
    'hiring.criteria.maintain',
    'organization.support.approve',
  ]) {
    await expect(
      await page.request.put(`${org}/business-grants/${session.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }

  const workforceContext = await newAppContext(browser);
  try {
    const staff = await workforceContext.newPage();
    await staff.setViewportSize({ width: 1440, height: 1000 });
    await signInWorkforce(staff);
    await staff.getByLabel('Search organizations', { exact: true }).fill('Harbor Studio Demo');
    await staff.getByRole('link', { name: 'Harbor Studio Demo', exact: true }).click();
    const operatorUrl = `${operatorOrigin}/organizations/${slug}`;
    await expectScreen(
      staff,
      operatorUrl,
      staff.getByRole('heading', { name: 'Harbor Studio Demo', exact: true }),
    );
    await expect(staff.getByText('Demo', { exact: true })).toBeVisible();
    await expect(
      staff.getByText('AI assistance is disabled by this policy.', { exact: true }).first(),
    ).toBeVisible();
    await staff.screenshot({
      path: testInfo.outputPath('operator-demo-overview.png'),
      animations: 'disabled',
    });

    const updateRollout = async (eligible: boolean, reason: string) => {
      const controls = staff.getByRole('tabpanel', { name: 'Capabilities', exact: true });
      await controls.getByRole('button', { name: 'Edit workforce controls', exact: true }).click();
      const editor = staff.getByRole('dialog', { name: 'Edit workforce controls', exact: true });
      const rollout = editor.getByRole('checkbox', { name: 'Include in rollout', exact: true });
      await rollout.setChecked(eligible);
      await editor.getByLabel('Reason', { exact: true }).fill(reason);
      await editor.getByRole('button', { name: 'Save controls', exact: true }).click();
      await expectSaved(controls);
    };

    await staff.getByRole('tab', { name: 'Capabilities', exact: true }).click();
    await updateRollout(false, 'Hold new publications until the pilot review.');
    await expect(
      staff
        .getByRole('region', { name: 'Workforce control history', exact: true })
        .getByText('Hold new publications until the pilot review.', { exact: true }),
    ).toBeVisible();
    await staff.screenshot({
      path: testInfo.outputPath('operator-capabilities.png'),
      animations: 'disabled',
    });

    const date = (days: number) =>
      new Date(Date.now() + days * 86_400_000).toISOString().slice(0, 10);
    const publishOpportunity = () =>
      post('/projects/expert-requests/opportunities', {
        title: 'Review workshop materials',
        description: 'A short review of the project workshop material.',
        startsOn: date(2),
        endsOn: date(4),
        interestDeadline: date(1),
        audience: 'Organization',
        personIds: [],
      } satisfies Schema['PublishExpertOpportunity']);
    expect((await publishOpportunity()).status()).toBe(422);

    const customerUrl = `${organizationOrigin}/organizations/${slug}`;
    await page.goto(customerUrl);
    const customerControls = page.getByRole('tab', { name: 'Capabilities', exact: true });
    await expectScreen(page, customerUrl, customerControls);
    await customerControls.click();
    const customerControl = page.getByRole('tabpanel', { name: 'Capabilities', exact: true });
    await customerControl
      .getByRole('checkbox', { name: 'Enable new opportunity publication', exact: true })
      .uncheck();
    await customerControl
      .getByRole('button', { name: 'Save capability setting', exact: true })
      .click();
    await expectSaved(customerControl);
    await updateRollout(true, 'Pilot review complete.');
    expect((await publishOpportunity()).status()).toBe(422);
    await customerControl
      .getByRole('checkbox', { name: 'Enable new opportunity publication', exact: true })
      .check();
    await customerControl
      .getByRole('button', { name: 'Save capability setting', exact: true })
      .click();
    await expectSaved(customerControl);
    await expect(await publishOpportunity()).toBeOK();

    await fundOrganization(browser, slug);
    const generate = async (instruction: string) => {
      const created = await post('/hiring/criteria');
      await expect(created).toBeOK();
      const criterion: Schema['CriterionDetail'] = await created.json();
      return post(`/hiring/criteria/${criterion.slug}/conversations`, {
        instruction,
        expectedVersion: criterion.version,
        scope: 1,
      });
    };
    await expect(await generate('Draft a rubric from the supplied notes.')).toBeOK();
    await generate('Simulate a provider outage for Operator review.');
    await staff.getByRole('tab', { name: 'Inference runs', exact: true }).click();
    const runs = staff.getByRole('table', { name: 'Inference runs', exact: true });
    await expect(runs.getByText('Completed', { exact: true })).toBeVisible();
    await expect(runs.getByText('Failed', { exact: true })).toBeVisible();
    await expect(runs.getByText('Simulate a provider outage for Operator review.')).toHaveCount(0);
    await staff.screenshot({
      path: testInfo.outputPath('operator-inference-runs.png'),
      animations: 'disabled',
    });

    const draft = await post('/handbook/authoring/pages', {
      slug: 'expense-policy',
      title: 'Expense policy',
      section: 'Finance',
      position: 0,
      markdown:
        '## Requesting reimbursement\n\nSubmit receipts within 14 days. Attach the approved purchase reference from the [finance portal](https://finance.example.com/receipts).',
    });
    await expect(draft).toBeOK();
    const pageDraft: Schema['HandbookPageDraft'] = await draft.json();
    await expect(
      await post('/handbook/authoring/pages/expense-policy/publish', {
        expectedVersion: pageDraft.version,
      }),
    ).toBeOK();

    await staff.getByRole('tab', { name: 'Support sessions', exact: true }).click();
    await staff.getByRole('button', { name: 'Request support access', exact: true }).click();
    const request = staff.getByRole('dialog', { name: 'Request support access', exact: true });
    const reason = 'Verify the reimbursement guidance shown to a member.';
    await request.getByLabel('Reason', { exact: true }).fill(reason);
    await request.getByRole('button', { name: 'Send request', exact: true }).click();
    const sessions = staff.getByRole('tabpanel', { name: 'Support sessions', exact: true });
    await expectSaved(sessions);
    await expect(sessions.getByText('Awaiting approval', { exact: true })).toBeVisible();
    await expect(
      sessions.getByRole('button', { name: 'Open approved page', exact: true }),
    ).toHaveCount(0);

    await page.getByRole('tab', { name: 'Support access', exact: true }).click();
    const support = page.getByRole('tabpanel', { name: 'Support access', exact: true });
    await support.getByRole('button', { name: 'Approve support session', exact: true }).click();
    const approval = await approveScope(page);
    await page.screenshot({
      path: testInfo.outputPath('customer-scope-approval.png'),
      animations: 'disabled',
    });
    await approval.getByRole('button', { name: 'Approve support session', exact: true }).click();
    await expectSaved(support);

    await sessions.getByRole('button', { name: 'Refresh sessions', exact: true }).click();
    await sessions.getByRole('button', { name: 'Open approved page', exact: true }).click();
    const view = staff.getByRole('dialog', { name: 'Expense policy', exact: true });
    await expect(
      view.getByRole('heading', { name: 'Requesting reimbursement', exact: true }),
    ).toBeVisible();
    // Tenant-authored links show their destination but cannot take staff out of the portal.
    await expect(view.getByText('(https://finance.example.com/receipts)')).toBeVisible();
    await expect(view.getByRole('link', { name: 'finance portal' })).toHaveCount(0);
    await staff.screenshot({
      path: testInfo.outputPath('operator-read-only-support.png'),
      animations: 'disabled',
    });
    await view.getByRole('button', { name: 'Close', exact: true }).click();

    await support.getByRole('button', { name: 'Refresh support activity', exact: true }).click();
    await expect(
      support.getByText('Effective member Casey Morgan · Approved by Casey Morgan', {
        exact: true,
      }),
    ).toBeVisible();
    await support.getByRole('button', { name: 'Revoke support access', exact: true }).click();
    await page
      .getByRole('dialog', { name: 'Revoke support access', exact: true })
      .getByRole('button', { name: 'Confirm revocation', exact: true })
      .click();
    await expectSaved(support);
    await page.screenshot({
      path: testInfo.outputPath('customer-support-audit.png'),
      animations: 'disabled',
    });

    await sessions.getByRole('button', { name: 'Refresh sessions', exact: true }).click();
    await expect(sessions.getByText('Revoked', { exact: true })).toBeVisible();
    const staffSupport = `${operatorOrigin}/api/operations/organizations/${slug}/support`;
    const supportResponse = await staff.request.get(staffSupport);
    await expect(supportResponse).toBeOK();
    const supportList: Schema['PagedResultOfSupportSession'] = await supportResponse.json();
    const revoked = supportList.items.find(
      (item) => item.reason === reason && item.status === 'Revoked',
    );
    expect(revoked).toBeDefined();
    expect((await staff.request.get(`${staffSupport}/${revoked!.id}/page`)).status()).toBe(404);
    await expect(
      sessions.getByRole('button', { name: 'Open approved page', exact: true }),
    ).toHaveCount(0);
    await staff.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(staff);
    await staff.screenshot({
      path: testInfo.outputPath('operator-support-mobile.png'),
      animations: 'disabled',
    });
  } finally {
    await workforceContext.close();
  }
});
