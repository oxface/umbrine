import type { components } from '../../../packages/api-client/src/generated/api';
import { employeeOrigin } from '../environment';
import { expect, newAppContext, test, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectScreen, openPopup } from '../readiness';

type Schema = components['schemas'];

const leaveDescription = 'Cover the on-call handover while I am out.';

async function session(page: Page) {
  const response = await page.request.get('/api/session');
  await expect(response).toBeOK();

  return (await response.json()) as Schema['SessionResponse'];
}

async function linkEmployee(
  owner: Page,
  organizationApi: string,
  headers: Record<string, string>,
  userId: string,
) {
  const peopleApi = `${organizationApi}/personnel/people`;
  const draft = await owner.request.post(peopleApi, {
    headers,
    data: { displayName: 'Riley Chen', contactEmail: null },
  });
  await expect(draft).toBeOK();
  const person = (await draft.json()) as Schema['PersonDetail'];
  const personApi = `${peopleApi}/${person.slug}`;
  const applied = await owner.request.post(`${personApi}/apply`, {
    headers,
    data: { expectedVersion: person.version },
  });
  await expect(applied).toBeOK();
  const profile = (await applied.json()) as Schema['PersonDetail'];
  await expect(
    await owner.request.put(`${personApi}/account`, {
      headers,
      data: { userId, expectedVersion: profile.version },
    }),
  ).toBeOK();
}

async function chooseLeaveOption(page: Page, field: string, option: string) {
  const trigger = page.getByRole('dialog').getByRole('combobox', { name: field, exact: true });
  await trigger.click();
  await chooseOption(trigger, page.getByRole('option', { name: option, exact: true }));
}

test('an employee requests leave and their colleague handles separate Inbox approval and coverage actions', async ({
  page: owner,
  browser,
}, testInfo) => {
  test.slow();
  const stamp = Date.now();
  const future = new Date(stamp);
  future.setUTCDate(future.getUTCDate() + 10);
  const leaveDate = future.toISOString().slice(0, 10);
  const employeeContext = await newAppContext(browser);
  try {
    await owner.goto('/');
    await register(owner, `leave-owner-${stamp}`);
    const organizationName = 'Leave Studio';
    const organizationSlug = await createOrganization(owner, organizationName);
    const organizationApi = `/api/organizations/${organizationSlug}`;
    const ownerSession = await session(owner);
    const headers = { 'X-CSRF-TOKEN': ownerSession.csrfToken };
    for (const permission of [
      'personnel.people.manage',
      'personnel.people.link-accounts',
      'personnel.absence.approve',
    ]) {
      await expect(
        await owner.request.put(`${organizationApi}/business-grants/${ownerSession.user.id}`, {
          headers,
          data: { permission, isGranted: true, expectedVersion: 0 },
        }),
      ).toBeOK();
    }

    await owner.getByRole('tab', { name: 'Membership', exact: true }).click();
    const username = `leave-employee-${stamp}`;
    const email = `${username}@example.test`;
    await owner.getByLabel('Recipient email').fill(email);
    await owner.getByRole('button', { name: 'Send invitation', exact: true }).click();
    const invitation = owner.getByLabel('Invitation link', { exact: true });
    await expect(invitation).toBeVisible();

    const employee = await employeeContext.newPage();
    await employee.goto(await invitation.inputValue());
    await register(employee, username, email);
    await expect(
      employee.getByRole('heading', { name: `Join ${organizationName}`, exact: true }),
    ).toBeVisible();
    await employee.getByRole('button', { name: 'Accept invitation', exact: true }).click();
    await expect(
      employee.getByRole('link', { name: 'Open organization', exact: true }),
    ).toBeVisible();
    await linkEmployee(owner, organizationApi, headers, (await session(employee)).user.id);

    const employeeArea = `${employeeOrigin}/organizations/${organizationSlug}`;
    const leavePath = `${employeeArea}/leave`;
    await employee.goto(`${employeeArea}/inbox`);
    await openPopup(
      employee.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
      employee.getByRole('dialog'),
    );
    await employee.getByRole('link', { name: 'Leave', exact: true }).click();
    await expectScreen(
      employee,
      leavePath,
      employee.getByRole('heading', { name: 'Leave', exact: true }),
    );
    await employee.getByRole('button', { name: 'Request leave', exact: true }).click();
    const employeePanel = employee.getByRole('dialog');
    await employeePanel.getByLabel('Start date', { exact: true }).fill(leaveDate);
    await employeePanel.getByLabel('End date', { exact: true }).fill(leaveDate);
    await employeePanel
      .getByLabel('Description (optional)', { exact: true })
      .fill(`  ${leaveDescription}  `);
    const approverPicker = employeePanel.getByRole('combobox', {
      name: 'Add an approver',
      exact: true,
    });
    const approverChoices = employee.getByRole('listbox');
    await openPopup(approverPicker, approverChoices);
    await approverChoices
      .getByRole('option', { name: ownerSession.user.displayName, exact: true })
      .click();
    await expect(
      employeePanel.getByRole('button', {
        name: `Remove ${ownerSession.user.displayName}`,
        exact: true,
      }),
    ).toBeVisible();
    await expect(approverChoices).toBeHidden();
    await chooseLeaveOption(employee, 'Covering colleague', ownerSession.user.displayName);
    const submitLeave = employeePanel.getByRole('button', { name: 'Request leave', exact: true });
    await expect(submitLeave).toBeEnabled();
    await employee.screenshot({ path: testInfo.outputPath('leave-request.png') });
    await submitLeave.click();
    await expect(
      employee.getByRole('status').filter({ hasText: 'Leave requested.' }),
    ).toBeVisible();
    const leave = employee.getByRole('row', { name: /Planned leave/ });
    await expect(leave.getByText('Pending', { exact: true })).toBeVisible();

    await owner.goto(leavePath);
    await owner.getByRole('tab', { name: 'My leave', exact: true }).click();
    await expect(owner.getByText(/link your Personnel record/)).toBeVisible();
    await owner.getByRole('tab', { name: 'Assigned actions', exact: true }).click();
    const assigned = owner.getByRole('row', { name: /Riley Chen/ });
    await assigned.getByRole('button').click();
    const ownerPanel = owner.getByRole('dialog');
    await expect(ownerPanel.getByText(leaveDescription, { exact: true })).toBeVisible();
    await expect(
      ownerPanel.getByRole('button', { name: 'Approve leave', exact: true }),
    ).toBeVisible();
    await expect(
      ownerPanel.getByRole('button', { name: 'Accept coverage', exact: true }),
    ).toBeVisible();
    await owner.screenshot({ path: testInfo.outputPath('leave-assigned-actions.png') });
    await ownerPanel.press('Escape');
    await expect(ownerPanel).toBeHidden();

    const inboxPath = `${employeeArea}/inbox`;
    await owner.goto(inboxPath);
    const pendingWork = owner.getByRole('region', { name: 'Pending work', exact: true });
    const approvalTask = pendingWork.getByRole('button', {
      name: /Decide leave request.*Riley Chen/,
    });
    const coverageTask = pendingWork.getByRole('button', {
      name: /Respond to leave coverage.*Riley Chen/,
    });
    await expectScreen(owner, inboxPath, approvalTask);
    await expect(coverageTask).toBeVisible();

    await approvalTask.click();
    const workspace = owner.getByRole('region', { name: 'Task workspace', exact: true });
    const approve = workspace.getByRole('button', { name: 'Approve leave', exact: true });
    const acceptCoverage = workspace.getByRole('button', { name: 'Accept coverage', exact: true });
    await expect(approve).toBeVisible();
    await expect(workspace.getByText(leaveDescription, { exact: true })).toBeVisible();
    await expect(acceptCoverage).toHaveCount(0);
    await owner.screenshot({ path: testInfo.outputPath('leave-inbox-approval.png') });
    await approve.click();
    await expect(owner.getByRole('status').filter({ hasText: 'Decision recorded.' })).toBeVisible();
    await expect(approvalTask).toHaveCount(0);
    await expect(coverageTask).toBeVisible();

    await employee.reload();
    await expect(leave.getByText('Pending', { exact: true })).toBeVisible();

    await owner.setViewportSize({ width: 390, height: 844 });
    await coverageTask.click();
    await expect(
      workspace.getByRole('button', { name: 'Back to inbox', exact: true }),
    ).toBeVisible();
    await expect(workspace.getByText(leaveDescription, { exact: true })).toBeVisible();
    await expect(acceptCoverage).toBeVisible();
    await expect(approve).toHaveCount(0);
    await expectNoHorizontalOverflow(owner);
    await owner.screenshot({ path: testInfo.outputPath('leave-inbox-coverage-mobile.png') });
    await acceptCoverage.click();
    await expect(owner.getByRole('status').filter({ hasText: 'Decision recorded.' })).toBeVisible();
    await expect(pendingWork.getByText('You have no pending work.', { exact: true })).toBeVisible();
    await expect(coverageTask).toHaveCount(0);

    await owner.goto(leavePath);
    await owner.getByRole('tab', { name: 'Assigned actions', exact: true }).click();
    await expect(
      owner.getByText('You have no leave actions to complete.', { exact: true }),
    ).toBeVisible();

    await employee.reload();
    await expect(leave.getByText('Confirmed', { exact: true })).toBeVisible();
    await employee.screenshot({ path: testInfo.outputPath('leave-confirmed.png') });
    await leave.getByRole('button').click();
    await expect(employeePanel.getByText(leaveDescription, { exact: true })).toBeVisible();
    await employeePanel.getByRole('button', { name: 'Cancel leave', exact: true }).click();
    await employeePanel.getByRole('button', { name: 'Confirm cancellation', exact: true }).click();
    await expect(leave.getByText('Cancelled', { exact: true })).toBeVisible();

    await employee.getByRole('button', { name: 'Report sickness', exact: true }).click();
    await expect(employeePanel.getByLabel('Description (optional)', { exact: true })).toHaveCount(
      0,
    );
    await employeePanel.getByRole('button', { name: 'Report sickness', exact: true }).click();
    await expect(
      employee.getByRole('status').filter({ hasText: 'Sickness reported.' }),
    ).toBeVisible();
    const sickness = employee.getByRole('row', { name: /Sickness/ });
    await expect(sickness.getByText('Reported', { exact: true })).toBeVisible();
    await sickness.getByRole('button').click();
    await expect(employeePanel.getByText(/Ongoing/)).toBeVisible();
    await employeePanel
      .getByRole('button', { name: 'Correct sickness report', exact: true })
      .click();
    await chooseLeaveOption(employee, 'Duration', 'Hours on one day');
    await employeePanel.getByLabel('Hours', { exact: true }).fill('2.5');
    await employeePanel.getByRole('button', { name: 'Save correction', exact: true }).click();
    await expect(
      employee.getByRole('status').filter({ hasText: 'Sickness report updated.' }),
    ).toBeVisible();
    await sickness.getByRole('button').click();
    await expect(employeePanel.getByText('2.5 hours', { exact: true })).toBeVisible();
    await employee.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(employee);
    await employee.screenshot({ path: testInfo.outputPath('leave-sickness-mobile.png') });
  } finally {
    await employeeContext.close();
  }
});
