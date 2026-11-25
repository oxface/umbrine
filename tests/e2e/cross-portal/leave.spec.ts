import type { TestInfo } from '@playwright/test';
import type { components } from '../../../packages/api-client/src/generated/api';
import { employeeOrigin, organizationOrigin, projectsOrigin } from '../environment';
import { expect, newAppContext, test, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen, openPopup } from '../readiness';

type Schema = components['schemas'];

const projectManagerName = 'Morgan Lee';
const deliveryProjectName = 'Atlas';
const leaveDescription = 'Cover the on-call handover while I am out.';
const approvalNote = 'The handover is ready.';
const rejectionNote = 'The team needs coverage on that date.';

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
  displayName = 'Riley Chen',
) {
  const peopleApi = `${organizationApi}/personnel/people`;
  const draft = await owner.request.post(peopleApi, {
    headers,
    data: { displayName, contactEmail: null },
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
  return profile;
}

async function chooseLeaveOption(page: Page, field: string, option: string) {
  const trigger = page.getByRole('dialog').getByRole('combobox', { name: field, exact: true });
  await trigger.click();
  await chooseOption(trigger, page.getByRole('option', { name: option, exact: true }));
}

async function configureAbsenceReporting(
  owner: Page,
  organizationApi: string,
  headers: Record<string, string>,
) {
  const projectsApi = `${organizationApi}/projects`;
  const created = await owner.request.post(projectsApi, {
    headers,
    data: { name: 'Internal absence', customerAccountId: null },
  });
  await expect(created).toBeOK();
  const project = (await created.json()) as Schema['Project'];
  for (const category of ['Paid leave', 'Unpaid leave', 'Sickness']) {
    await expect(
      await owner.request.post(`${projectsApi}/${project.id}/articles`, {
        headers,
        data: { name: category },
      }),
    ).toBeOK();
  }

  await owner.reload();
  await owner.getByRole('tab', { name: 'Time reporting', exact: true }).click();
  await expect(owner.getByLabel('Default weekly hours', { exact: true })).toHaveValue('40');
  const person = owner.getByRole('combobox', { name: 'Add a person-specific target' });
  const people = owner.getByRole('listbox');
  await openPopup(person, people);
  await people.getByRole('option', { name: 'Riley Chen', exact: true }).click();
  await expect(people).toBeHidden();
  await owner.getByLabel('Weekly hours for Riley Chen', { exact: true }).fill('32');

  for (const category of ['Paid leave', 'Unpaid leave', 'Sickness']) {
    for (const [field, value] of [
      ['project', 'Internal absence'],
      ['article', category],
    ]) {
      const picker = owner.getByRole('combobox', { name: `${category} ${field}`, exact: true });
      await picker.click();
      await chooseOption(picker, owner.getByRole('option', { name: value!, exact: true }));
    }
  }

  await owner.getByRole('button', { name: 'Save reporting settings', exact: true }).click();
  await expectSaved(owner);
}

async function configureProjectManager(
  owner: Page,
  organizationApi: string,
  organizationSlug: string,
  headers: Record<string, string>,
  employeePersonId: string,
  assignmentDate: string,
  testInfo: TestInfo,
) {
  const response = await owner.request.post(`${organizationApi}/projects`, {
    headers,
    data: { name: deliveryProjectName, customerAccountId: null },
  });
  await expect(response).toBeOK();
  const project = (await response.json()) as Schema['Project'];
  await expect(
    await owner.request.post(`${organizationApi}/projects/${project.id}/assignments`, {
      headers,
      data: {
        personId: employeePersonId,
        responsibility: 'Developer',
        startsOn: assignmentDate,
        endsOn: assignmentDate,
      },
    }),
  ).toBeOK();

  const projectPage = await owner.context().newPage();
  try {
    const projectPath = `${projectsOrigin}/organizations/${organizationSlug}/projects/${project.id}`;
    await projectPage.goto(projectPath);
    const manager = projectPage.getByRole('region', { name: 'Project manager', exact: true });
    await expectScreen(projectPage, projectPath, manager);
    await manager.getByRole('button', { name: 'Change project manager', exact: true }).click();
    const editor = projectPage.getByRole('dialog', { name: 'Change project manager', exact: true });
    const picker = editor.getByRole('combobox', { name: 'Project manager', exact: true });
    await picker.click();
    await chooseOption(
      picker,
      projectPage.getByRole('option', { name: projectManagerName, exact: true }),
    );
    await editor.getByRole('button', { name: 'Save project manager', exact: true }).click();
    await expect(editor).toBeHidden();
    await expect(manager.getByText(projectManagerName, { exact: true })).toBeVisible();
    await projectPage.screenshot({ path: testInfo.outputPath('leave-project-manager.png') });
  } finally {
    await projectPage.close();
  }
}

test('an employee selects a suggested manager and their colleague handles separate Inbox approval and coverage actions', async ({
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
    await register(owner, `leave-owner-${stamp}`, undefined, { first: 'Morgan', last: 'Lee' });
    const organizationName = 'Leave Studio';
    const organizationSlug = await createOrganization(owner, organizationName);
    const organizationApi = `/api/organizations/${organizationSlug}`;
    const ownerSession = await session(owner);
    const headers = { 'X-CSRF-TOKEN': ownerSession.csrfToken };
    for (const permission of [
      'personnel.people.manage',
      'personnel.people.link-accounts',
      'personnel.absence.approve',
      'projects.catalogue.manage',
      'projects.assignments.manage',
      'time-reporting.settings.manage',
      'time-reporting.coverage.view',
      'time-reporting.months.close',
      'time-reporting.absence-adjustments.approve',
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
    const employeeSession = await session(employee);
    const employeePerson = await linkEmployee(
      owner,
      organizationApi,
      headers,
      employeeSession.user.id,
    );
    const employeeSlug = employeePerson.slug;
    await linkEmployee(owner, organizationApi, headers, ownerSession.user.id, projectManagerName);
    await configureProjectManager(
      owner,
      organizationApi,
      organizationSlug,
      headers,
      employeePerson.id,
      leaveDate,
      testInfo,
    );
    await configureAbsenceReporting(owner, organizationApi, headers);
    await owner.screenshot({
      path: testInfo.outputPath('absence-reporting-settings.png'),
      fullPage: true,
    });

    const employeeArea = `${employeeOrigin}/organizations/${organizationSlug}`;
    const leavePath = `${employeeArea}/leave`;
    const reportPath = `${employeeArea}/time-reporting`;
    const leaveMonthPath = `${reportPath}?month=${leaveDate.slice(0, 7)}-01`;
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
    await chooseLeaveOption(employee, 'Duration', 'Hours on one day');
    await employeePanel.getByLabel('Start date', { exact: true }).fill(leaveDate);
    await employeePanel.getByLabel('Hours', { exact: true }).fill('2');
    const description = employeePanel.getByLabel('Description (optional)', { exact: true });
    await description.fill(leaveDescription);
    const suggested = employeePanel.getByRole('region', {
      name: 'Suggested project managers',
      exact: true,
    });
    await expect(suggested.getByText(deliveryProjectName, { exact: true })).toBeVisible();
    await expect(
      employeePanel.getByRole('combobox', { name: 'Add an approver', exact: true }),
    ).toBeVisible();
    await employee.screenshot({ path: testInfo.outputPath('leave-project-suggestions.png') });
    await employee.setViewportSize({ width: 390, height: 844 });
    await suggested.scrollIntoViewIfNeeded();
    await expect(suggested).toBeInViewport();
    await expectNoHorizontalOverflow(employee);
    await employee.screenshot({
      path: testInfo.outputPath('leave-project-suggestions-mobile.png'),
    });
    await employee.setViewportSize({ width: 1280, height: 720 });
    await suggested.getByRole('button', { name: `Add ${projectManagerName}`, exact: true }).click();
    await expect(
      employeePanel.getByRole('button', {
        name: `Remove ${ownerSession.user.displayName}`,
        exact: true,
      }),
    ).toBeVisible();
    await chooseLeaveOption(employee, 'Covering colleague', ownerSession.user.displayName);
    const submitLeave = employeePanel.getByRole('button', { name: 'Request leave', exact: true });
    await expect(submitLeave).toBeEnabled();
    await employee.screenshot({ path: testInfo.outputPath('leave-request.png') });

    // Exercise trimming on submit after capturing the form with normal input.
    await description.fill(`  ${leaveDescription}  `);
    const [request] = await Promise.all([
      employee.waitForRequest(
        (request) =>
          request.method() === 'POST' &&
          new URL(request.url()).pathname.endsWith('/absences/leave'),
      ),
      submitLeave.click(),
    ]);
    expect(request.postDataJSON()).toMatchObject({ description: leaveDescription });
    await expect(
      employee.getByRole('status').filter({ hasText: 'Leave requested.' }),
    ).toBeVisible();
    const leave = employee.getByRole('row', { name: /Planned leave/ });
    await expect(leave.getByText('Pending', { exact: true })).toBeVisible();
    await employee.goto(leaveMonthPath);
    const pendingEntry = employee.getByRole('row').filter({ hasText: 'Pending leave' });
    await expect(pendingEntry.getByText('2', { exact: true })).toBeVisible();
    await expect(pendingEntry.getByRole('checkbox')).toHaveCount(0);
    await employee.screenshot({ path: testInfo.outputPath('leave-reporting-pending.png') });
    const employeeSpan = employee.getByRole('combobox', { name: 'Time span', exact: true });
    await employeeSpan.click();
    await chooseOption(employeeSpan, employee.getByRole('option', { name: 'Week', exact: true }));
    await employee.getByLabel('Week containing', { exact: true }).fill(leaveDate);
    const ownCoverage = employee.getByRole('region', { name: 'Reporting coverage', exact: true });
    await expect(ownCoverage.getByText('32 h', { exact: true })).toHaveCount(2);
    await expect(ownCoverage.getByText('2 h', { exact: true })).toBeVisible();
    await employee.screenshot({ path: testInfo.outputPath('reporting-coverage-employee.png') });
    await employee.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(employee);
    await employee.screenshot({
      path: testInfo.outputPath('reporting-coverage-employee-mobile.png'),
    });
    await employee.setViewportSize({ width: 1280, height: 720 });

    await owner.getByRole('tab', { name: 'Reporting coverage', exact: true }).click();
    await owner.getByRole('tab', { name: 'People', exact: true }).click();
    const coordinatorSpan = owner.getByRole('combobox', { name: 'Time span', exact: true });
    await coordinatorSpan.click();
    await chooseOption(coordinatorSpan, owner.getByRole('option', { name: 'Week', exact: true }));
    await owner.getByLabel('Date in period', { exact: true }).fill(leaveDate);
    const roster = owner.getByRole('table', { name: 'Reporting coverage', exact: true });
    const reporter = roster.getByRole('row', { name: /Riley Chen/ });
    await expect(reporter.getByRole('cell', { name: '32 h', exact: true })).toHaveCount(2);
    await expect(reporter.getByRole('cell', { name: '2 h', exact: true })).toBeVisible();
    await owner.screenshot({ path: testInfo.outputPath('reporting-coverage-coordinator.png') });
    await owner.getByRole('tab', { name: 'Time reporting', exact: true }).click();
    await owner.getByLabel('Weekly hours for Riley Chen', { exact: true }).fill('30');
    await owner.getByRole('button', { name: 'Save reporting settings', exact: true }).click();
    await expectSaved(owner);
    await owner.getByRole('tab', { name: 'Reporting coverage', exact: true }).click();
    await owner.getByRole('tab', { name: 'People', exact: true }).click();
    await coordinatorSpan.click();
    await chooseOption(coordinatorSpan, owner.getByRole('option', { name: 'Week', exact: true }));
    await owner.getByLabel('Date in period', { exact: true }).fill(leaveDate);
    await expect(reporter.getByRole('cell', { name: '30 h', exact: true })).toHaveCount(2);

    await employee.goto(leavePath);

    await owner.goto(leavePath);
    await owner.getByRole('tab', { name: 'My leave', exact: true }).click();
    await expect(owner.getByRole('button', { name: 'Request leave', exact: true })).toBeVisible();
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
    await workspace.getByRole('button', { name: 'Reject leave', exact: true }).click();
    await expect(workspace.getByText('Enter a reason for rejecting this leave.')).toBeVisible();
    await workspace.getByLabel('Decision note', { exact: true }).fill(approvalNote);
    await owner.screenshot({
      path: testInfo.outputPath('leave-inbox-approval.png'),
      fullPage: true,
    });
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
    await employee.goto(leaveMonthPath);
    await expectScreen(
      employee,
      leaveMonthPath,
      employee.getByRole('heading', { name: 'Time reporting', exact: true }),
    );
    const automaticLeave = employee.getByRole('row').filter({ hasText: 'Automatically accepted' });
    await expect(automaticLeave).toHaveCount(1);
    await expect(automaticLeave.getByText('2', { exact: true })).toBeVisible();
    await expect(ownCoverage.getByText('2 h', { exact: true })).toBeVisible();
    await expect(automaticLeave.getByText('Internal absence', { exact: true })).toBeVisible();
    await expect(automaticLeave.getByRole('checkbox')).toHaveCount(0);
    await automaticLeave.getByRole('button', { name: 'Internal absence', exact: true }).click();
    await expect(
      employeePanel.getByText('Generated from your Personnel absence record.'),
    ).toBeVisible();
    await expect(employeePanel.getByText(leaveDescription, { exact: true })).toHaveCount(0);
    await employee.screenshot({ path: testInfo.outputPath('absence-reporting-leave.png') });

    await employee.goto(leavePath);
    await leave.getByRole('button').click();
    await expect(employeePanel.getByText(leaveDescription, { exact: true })).toBeVisible();
    await expect(employeePanel.getByText(approvalNote, { exact: true })).toBeVisible();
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

    await employee.setViewportSize({ width: 1280, height: 720 });
    await employee.goto(reportPath);
    const automaticSickness = employee
      .getByRole('row')
      .filter({ hasText: 'Automatically accepted' });
    await expect(automaticSickness).toHaveCount(1);
    await expect(automaticSickness.getByText('2.5', { exact: true })).toBeVisible();
    await expect(automaticSickness).toContainText('Sickness');
    await employee.reload();
    await expect(automaticSickness).toHaveCount(1);
    await employee.screenshot({ path: testInfo.outputPath('absence-reporting-my-time.png') });

    const secondLeave = await employee.request.post(
      `${organizationApi}/personnel/people/${employeeSlug}/absences/leave`,
      {
        headers: { 'X-CSRF-TOKEN': (await session(employee)).csrfToken },
        data: {
          period: { startOn: leaveDate, endOn: leaveDate, hours: 3 },
          isPaid: true,
          approverUserIds: [ownerSession.user.id],
          coveringUserId: ownerSession.user.id,
        },
      },
    );
    await expect(secondLeave).toBeOK();
    await owner.setViewportSize({ width: 1280, height: 720 });
    await owner.goto(inboxPath);
    await approvalTask.click();
    await workspace.getByLabel('Decision note', { exact: true }).fill(rejectionNote);
    await workspace.getByRole('button', { name: 'Reject leave', exact: true }).click();
    await expect(approvalTask).toHaveCount(0);

    await employee.goto(leaveMonthPath);
    const rejectedEntry = employee.getByRole('row').filter({ hasText: 'Leave rejected' });
    await expect(rejectedEntry.getByText('3', { exact: true })).toBeVisible();
    const hoursSummary = employee.getByRole('row', { name: 'Hours summary', exact: true });
    await expect(hoursSummary).not.toContainText('3 h');
    await employee.screenshot({ path: testInfo.outputPath('leave-reporting-rejected.png') });
    await employee.goto(leavePath);
    const rejectedLeave = employee.getByRole('row').filter({ hasText: 'Rejected' });
    await rejectedLeave.getByRole('button').click();
    await expect(employeePanel.getByText(rejectionNote, { exact: true })).toBeVisible();
    await employee.screenshot({
      path: testInfo.outputPath('leave-rejection-note.png'),
      fullPage: true,
    });

    const timeApi = `${organizationApi}/time-reporting`;
    const settingsResponse = await owner.request.get(`${timeApi}/settings`);
    await expect(settingsResponse).toBeOK();
    const { settings } =
      (await settingsResponse.json()) as Schema['TimeReportingSettingsWorkspace'];
    await expect(
      await owner.request.put(`${timeApi}/settings`, {
        headers,
        data: {
          defaultWeeklyHours: settings.defaultWeeklyHours,
          personalTargets: settings.personalTargets.map((person) => ({
            ...person,
            weeklyHours: 0,
          })),
          mappings: settings.mappings,
          expectedVersion: settings.version,
          deadlines: settings.deadlines,
        },
      }),
    ).toBeOK();

    const original = new Date(stamp);
    original.setUTCDate(0);
    const originalDate = original.toISOString().slice(0, 10);
    const historicalMonth = originalDate.slice(0, 7) + '-01';
    const postingMonth = new Date(stamp).toISOString().slice(0, 7) + '-01';
    const employeeHeaders = { 'X-CSRF-TOKEN': (await session(employee)).csrfToken };
    const recorded = await employee.request.post(
      `${organizationApi}/personnel/people/${employeeSlug}/absences/sickness`,
      {
        headers: employeeHeaders,
        data: { period: { startOn: originalDate, endOn: originalDate, hours: 8 }, isPaid: true },
      },
    );
    await expect(recorded).toBeOK();
    const historicalSickness = (await recorded.json()) as Schema['AbsenceDetail'];

    const organizationUrl = `${organizationOrigin}/organizations/${organizationSlug}`;
    await owner.setViewportSize({ width: 1440, height: 1000 });
    await owner.goto(organizationUrl);
    await expectScreen(
      owner,
      organizationUrl,
      owner.getByRole('heading', { name: organizationName, exact: true }),
    );
    await owner.getByRole('tab', { name: 'Reporting coverage', exact: true }).click();
    await owner.getByRole('tab', { name: 'People', exact: true }).click();
    await owner.getByLabel('Date in period', { exact: true }).fill(originalDate);
    const riley = owner.getByRole('row', { name: /Riley Chen/ });
    await expect(riley.getByText('Ready to close', { exact: true })).toBeVisible();
    await riley.getByRole('button', { name: 'Review closure', exact: true }).click();
    const closeMonth = owner.getByRole('alertdialog', { name: 'Close month for Riley Chen' });
    await closeMonth.getByRole('button', { name: 'Close month', exact: true }).click();
    await expect(closeMonth).toBeHidden();
    await expect(riley.getByText('Closed', { exact: true })).toBeVisible();

    await employee.goto(leavePath);
    const historicalLabel = new Intl.DateTimeFormat('en-US', {
      dateStyle: 'medium',
      timeZone: 'UTC',
    }).format(new Date(`${originalDate}T00:00:00Z`));
    const historicalRow = employee
      .getByRole('row', { name: /Sickness/ })
      .filter({ has: employee.getByRole('button', { name: historicalLabel, exact: true }) });
    await historicalRow.getByRole('button').click();
    await employeePanel
      .getByRole('button', { name: 'Correct sickness report', exact: true })
      .click();
    await employeePanel.getByLabel('Hours', { exact: true }).fill('4');
    await employeePanel.getByRole('button', { name: 'Save correction', exact: true }).click();
    await expect(
      employee.getByRole('status').filter({ hasText: 'Sickness report updated.' }),
    ).toBeVisible();

    expect((await employee.request.get(`${timeApi}/absence-adjustments`)).status()).toBe(403);
    await owner.getByRole('tab', { name: 'Absence adjustments', exact: true }).click();
    const queue = owner.getByRole('table', { name: 'Absence adjustments', exact: true });
    const proposal = queue.getByRole('row', { name: /Riley Chen.*Sickness/ });
    await expect(
      proposal.getByText('Awaiting coordinator approval', { exact: true }),
    ).toBeVisible();
    await proposal.getByRole('button', { name: 'Riley Chen', exact: true }).click();
    const proposalPanel = owner.getByRole('dialog', { name: 'Absence adjustment', exact: true });
    await expect(proposalPanel.getByRole('cell', { name: '-4', exact: true })).toBeVisible();
    await expect(
      proposalPanel.getByText(String(Number(historicalSickness.version) + 1), { exact: true }),
    ).toBeVisible();
    await owner.screenshot({
      path: testInfo.outputPath('absence-reconciliation-review.png'),
      animations: 'disabled',
    });

    await employee.setViewportSize({ width: 1440, height: 1000 });
    const laterReport = `${reportPath}?month=${postingMonth}`;
    await employee.goto(laterReport);
    const adjustmentRow = employee.getByRole('row', {
      name: /Absence adjustment.*Internal absence.*Sickness/,
    });
    await expectScreen(employee, laterReport, adjustmentRow);
    await expect(
      adjustmentRow.getByText('Awaiting coordinator approval', { exact: true }),
    ).toBeVisible();

    await proposalPanel
      .getByRole('button', { name: 'Approve reporting adjustment', exact: true })
      .click();
    await expect(proposalPanel.getByText('Adjustment applied', { exact: true })).toBeVisible();
    await proposalPanel.getByRole('button', { name: 'Close', exact: true }).click();
    await expect(proposal.getByText('Adjustment applied', { exact: true })).toBeVisible();
    await owner.screenshot({
      path: testInfo.outputPath('absence-reconciliation-applied.png'),
      animations: 'disabled',
    });

    await employee.reload();
    await expectScreen(employee, laterReport, adjustmentRow);
    await expect(adjustmentRow.getByText('Adjustment applied', { exact: true })).toBeVisible();
    await expect(adjustmentRow.getByRole('cell', { name: '-4', exact: true })).toBeVisible();
    await employee.screenshot({
      path: testInfo.outputPath('absence-reconciliation-employee.png'),
      animations: 'disabled',
    });

    const closedReport = `${reportPath}?month=${historicalMonth}`;
    await employee.goto(closedReport);
    const closedSickness = employee.getByRole('row', {
      name: /Internal absence.*Sickness.*8.*Automatically accepted/,
    });
    await expectScreen(employee, closedReport, closedSickness);
    await expect(employee.getByText(/^Month closed on/)).toBeVisible();
    await employee.screenshot({
      path: testInfo.outputPath('absence-reconciliation-original.png'),
      animations: 'disabled',
    });
  } finally {
    await employeeContext.close();
  }
});
