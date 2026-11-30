import type { components } from '../../../packages/api-client/src/generated/api';
import { employeeOrigin, mailOrigin, organizationOrigin } from '../environment';
import { expect, newAppContext, test, type Locator, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { readMail } from '../mail';
import { createOrganization } from '../organizations';
import { expectAddress, expectSaved, expectScreen } from '../readiness';
import { chooseLeaveOption, linkEmployee, session } from './leave-fixtures';

type Schema = components['schemas'];
const rejectionNote = 'The team needs coverage on that date.';

async function expectLeaveDetails(page: Page, url: string, landmark: Locator) {
  await expectAddress(page, url);
  await expect(page.getByRole('dialog', { name: 'Absence details', exact: true })).toBeVisible();
  await expect(landmark).toBeVisible();
}

test('Planned leave notifications reach approvers, covering colleagues and requesters', async ({
  page: approver,
  browser,
}, info) => {
  test.setTimeout(150_000);
  const stamp = Date.now();
  const approverEmail = `leave-approver-${stamp}@example.test`;
  const employeeContext = await newAppContext(browser, { viewport: { width: 390, height: 844 } });
  const covererContext = await newAppContext(browser, { viewport: { width: 1280, height: 840 } });

  try {
    await approver.goto('/');
    await register(approver, `leave-approver-${stamp}`, approverEmail, {
      first: 'Morgan',
      last: 'Lee',
    });
    const slug = await createOrganization(approver, 'Atlas Studio');
    const api = `/api/organizations/${slug}`;
    const approverSession = await session(approver);
    const headers = { 'X-CSRF-TOKEN': approverSession.csrfToken };
    for (const permission of [
      'personnel.people.manage',
      'personnel.people.link-accounts',
      'personnel.people.assign-hr',
      'personnel.absence.approve',
      'growth.review.prepare',
    ]) {
      await expect(
        await approver.request.put(`${api}/business-grants/${approverSession.user.id}`, {
          headers,
          data: { permission, isGranted: true, expectedVersion: 0 },
        }),
      ).toBeOK();
    }

    async function admit(page: Page, role: string, name: { first: string; last: string }) {
      const username = `leave-${role}-${stamp}`;
      const email = `${username}@example.test`;
      const invitation = await approver.request.post(`${api}/invitations`, {
        headers,
        data: { email },
      });
      await expect(invitation).toBeOK();
      const { token } = (await invitation.json()) as Schema['CreatedInvitation'];
      await page.goto(`${organizationOrigin}/invitations/${token}`);
      await register(page, username, email, name);
      await page.getByRole('button', { name: 'Accept invitation', exact: true }).click();
      await expect(
        page.getByRole('link', { name: 'Open organization', exact: true }),
      ).toBeVisible();
      return { email, session: await session(page) };
    }

    const employee = await employeeContext.newPage();
    const coverer = await covererContext.newPage();
    const requester = await admit(employee, 'requester', { first: 'Riley', last: 'Chen' });
    const coverage = await admit(coverer, 'coverer', { first: 'Alex', last: 'Patel' });
    const person = await linkEmployee(approver, api, headers, requester.session.user.id);
    const personPath = `${api}/personnel/people/${person.slug}`;
    const current = await approver.request.get(personPath);
    await expect(current).toBeOK();
    const { version } = (await current.json()) as Schema['PersonDetail'];
    await expect(
      await approver.request.put(personPath + '/responsible-hr', {
        headers,
        data: { userId: approverSession.user.id, isAssigned: true, expectedVersion: version },
      }),
    ).toBeOK();

    const employeeHeaders = { 'X-CSRF-TOKEN': requester.session.csrfToken };
    await expect(
      await employee.request.post(
        `${organizationOrigin}${api}/growth/performance-reviews/requests/mine`,
        { headers: employeeHeaders, data: { note: 'I would like to plan my next review.' } },
      ),
    ).toBeOK();
    const root = `${employeeOrigin}/organizations/${slug}`;
    const notifications = `${root}/notifications`;
    const future = new Date(stamp);
    future.setUTCDate(future.getUTCDate() + 10);
    const firstDate = future.toISOString().slice(0, 10);
    future.setUTCDate(future.getUTCDate() + 7);
    const secondDate = future.toISOString().slice(0, 10);
    const privateDescription = 'My private leave note.';
    async function requestLeave(date: string) {
      const response = await employee.request.post(
        `${organizationOrigin}${api}/personnel/people/${person.slug}/absences/leave`,
        {
          headers: employeeHeaders,
          data: {
            period: { startOn: date, endOn: date, hours: null },
            isPaid: true,
            approverUserIds: [approverSession.user.id],
            coveringUserId: coverage.session.user.id,
            description: privateDescription,
          },
        },
      );
      await expect(response).toBeOK();
      return (await response.json()) as Schema['AbsenceDetail'];
    }

    async function openNotices(page: Page) {
      await page.goto(notifications);
      const feed = page.getByRole('region', { name: 'Notification list', exact: true });
      await expectScreen(page, notifications, feed);
      return feed;
    }

    const leave = await requestLeave(firstDate);
    const home = `${root}/home`;
    const pending = approver.getByRole('region', { name: 'Pending work', exact: true });
    await approver.goto(employeeOrigin);
    await expectScreen(approver, home, pending);
    await expect(pending.getByText('Decide leave request', { exact: true })).toBeVisible();
    await expect(pending.getByText(privateDescription)).toHaveCount(0);
    await pending.getByRole('link', { name: 'Open Inbox', exact: true }).click();
    await expectScreen(
      approver,
      `${root}/inbox`,
      approver.getByRole('heading', { name: 'Inbox', exact: true }),
    );
    const approvalPanel = await openNotices(approver);
    const approval = approvalPanel
      .getByRole('listitem')
      .filter({ hasText: 'Planned leave approval requested' });
    const approvalLink = approval.getByRole('link', { name: 'Open approval', exact: true });
    const coveragePanel = await openNotices(coverer);
    const coverageCard = coveragePanel
      .getByRole('listitem')
      .filter({ hasText: 'Planned leave coverage requested' });
    const coverageLink = coverageCard.getByRole('link', {
      name: 'Open coverage request',
      exact: true,
    });
    await expect(approvalLink).toBeVisible();
    await expect(coverageLink).toBeVisible();
    await expect(approvalPanel.getByRole('listitem')).toHaveCount(2);
    await expect(approvalPanel.getByRole('listitem').nth(0)).toContainText(
      'Planned leave approval requested',
    );
    await expect(approvalPanel.getByRole('listitem').nth(1)).toContainText(
      'Performance review requested',
    );
    for (const [pageIndex, source] of [
      [0, 'leave'],
      [1, 'growth'],
    ] as const) {
      const response = await approver.request.get(
        `${api}/employee/notifications?pageIndex=${pageIndex}&pageSize=1`,
      );
      await expect(response).toBeOK();
      const { items, totalCount } = (await response.json()) as {
        items: Schema['EmployeeNotification'][];
        totalCount: number;
      };
      expect(totalCount).toBe(2);
      expect(items).toHaveLength(1);
      expect(items[0][source]).toBeTruthy();
    }

    const approvalUrl = `${root}/leave?absence=${leave.id}&view=approval`;
    const coverageUrl = `${root}/leave?absence=${leave.id}&view=coverage`;
    for (const [page, recipient, subject, link] of [
      [approver, approverEmail, /^Planned leave approval requested$/, approvalUrl],
      [coverer, coverage.email, /^Planned leave coverage requested$/, coverageUrl],
    ] as const) {
      const mail = await readMail(page, recipient, subject);
      expect(mail.Text).toContain(link);
      expect(mail.Text).not.toContain(privateDescription);
    }

    await approver.screenshot({
      path: info.outputPath('combined-notifications.png'),
      animations: 'disabled',
    });
    await coverer.screenshot({
      path: info.outputPath('leave-coverage-notification.png'),
      animations: 'disabled',
    });
    const reviewNotice = approvalPanel
      .getByRole('listitem')
      .filter({ hasText: 'Performance review requested' });
    await reviewNotice.getByRole('button', { name: 'Mark as read', exact: true }).click();
    await expect(reviewNotice.getByText('Read', { exact: true })).toBeVisible();
    await expect(approval.getByText('Unread', { exact: true })).toBeVisible();
    await approval.getByRole('button', { name: 'Mark as read', exact: true }).click();
    await expect(approval.getByText('Read', { exact: true })).toBeVisible();
    await approvalLink.click();
    const approve = approver.getByRole('button', { name: 'Approve leave', exact: true });
    await expectLeaveDetails(approver, approvalUrl, approve);
    await expect(
      approver.getByRole('button', { name: 'Accept coverage', exact: true }),
    ).toHaveCount(0);
    await approve.click();
    await expectSaved(approver);
    await approver.goto(home);
    await expectScreen(approver, home, pending);
    await expect(pending.getByText('You have no pending tasks.', { exact: true })).toBeVisible();
    await expect(
      (await openNotices(approver)).getByText('Planned leave approval requested', { exact: true }),
    ).toHaveCount(0);

    await coverageLink.click();
    const acceptCoverage = coverer.getByRole('button', { name: 'Accept coverage', exact: true });
    await expectLeaveDetails(coverer, coverageUrl, acceptCoverage);
    await expect(coverer.getByRole('button', { name: 'Approve leave', exact: true })).toHaveCount(
      0,
    );
    await coverer.screenshot({
      path: info.outputPath('leave-coverage-response.png'),
      animations: 'disabled',
    });
    await acceptCoverage.click();
    await expectSaved(coverer);

    const requesterPanel = await openNotices(employee);
    const confirmed = requesterPanel
      .getByRole('listitem')
      .filter({ hasText: 'Planned leave confirmed' });
    const openConfirmed = confirmed.getByRole('link', { name: 'Open leave record', exact: true });
    await expect(openConfirmed).toBeVisible();
    await expectNoHorizontalOverflow(employee);
    await employee.screenshot({
      path: info.outputPath('leave-confirmed-notification-mobile.png'),
      animations: 'disabled',
    });
    const ownUrl = `${root}/leave?absence=${leave.id}&view=own`;
    expect((await readMail(employee, requester.email, /^Planned leave confirmed$/)).Text).toContain(
      ownUrl,
    );
    const mailbox = await employeeContext.newPage();
    await mailbox.goto(mailOrigin);
    await mailbox.getByText('Planned leave confirmed', { exact: true }).click();
    await expect(
      mailbox.getByText('Open the leave record in Umbrine:', { exact: false }).first(),
    ).toBeVisible();
    await mailbox.screenshot({
      path: info.outputPath('leave-confirmed-email.png'),
      animations: 'disabled',
    });
    await mailbox.close();

    await openConfirmed.click();
    const cancel = employee.getByRole('button', { name: 'Cancel leave', exact: true });
    await expectLeaveDetails(employee, ownUrl, cancel);
    await expect(
      employee.getByRole('dialog').getByText('Confirmed', { exact: true }),
    ).toBeVisible();
    await cancel.click();
    await employee.getByRole('button', { name: 'Confirm cancellation', exact: true }).click();
    await expectSaved(employee);
    const cancelledUrl = `${root}/leave?absence=${leave.id}&view=cancelled`;
    for (const [page, recipient] of [
      [approver, approverEmail],
      [coverer, coverage.email],
    ] as const) {
      expect((await readMail(page, recipient, /^Planned leave cancelled$/)).Text).toContain(
        cancelledUrl,
      );
      const panel = await openNotices(page);
      await panel
        .getByRole('listitem')
        .filter({ hasText: 'Planned leave cancelled' })
        .getByRole('link', { name: 'Open leave record', exact: true })
        .click();
      await expectLeaveDetails(
        page,
        cancelledUrl,
        page.getByRole('dialog').getByText('Cancelled', { exact: true }),
      );
    }

    const second = await requestLeave(secondDate);
    const secondCoverageUrl = `${root}/leave?absence=${second.id}&view=coverage`;
    const nextCoverage = await openNotices(coverer);
    await nextCoverage.getByRole('link', { name: 'Open coverage request', exact: true }).click();
    const decline = coverer.getByRole('button', { name: 'Decline coverage', exact: true });
    await expectLeaveDetails(coverer, secondCoverageUrl, decline);
    await decline.click();
    await expectSaved(coverer);
    const secondOwnUrl = `${root}/leave?absence=${second.id}&view=own`;
    const needsCoverage = await openNotices(employee);
    await expect(
      needsCoverage.getByText('Planned leave needs a new covering colleague', { exact: true }),
    ).toBeVisible();
    expect(
      (await readMail(employee, requester.email, /^Planned leave needs a new covering colleague$/))
        .Text,
    ).toContain(secondOwnUrl);
    await employee.screenshot({
      path: info.outputPath('leave-coverage-declined-mobile.png'),
      animations: 'disabled',
    });
    await needsCoverage.getByRole('link', { name: 'Open leave record', exact: true }).click();
    const replace = employee.getByRole('button', {
      name: 'Replace covering colleague',
      exact: true,
    });
    await expectLeaveDetails(employee, secondOwnUrl, replace);
    await replace.click();
    await chooseLeaveOption(employee, 'Covering colleague', approverSession.user.displayName);
    await employee
      .getByRole('dialog')
      .getByRole('button', { name: 'Replace covering colleague', exact: true })
      .click();
    await expectSaved(employee);
    const secondApprovalPanel = await openNotices(approver);
    const secondApproval = secondApprovalPanel.getByRole('link', {
      name: 'Open approval',
      exact: true,
    });
    await expect(
      secondApprovalPanel.getByRole('link', { name: 'Open coverage request', exact: true }),
    ).toBeVisible();
    await secondApproval.click();
    const reject = approver.getByRole('button', { name: 'Reject leave', exact: true });
    await expectLeaveDetails(approver, `${root}/leave?absence=${second.id}&view=approval`, reject);
    await approver.getByLabel('Decision note', { exact: true }).fill(rejectionNote);
    await reject.click();
    await expectSaved(approver);
    const rejected = await openNotices(employee);
    await expect(rejected.getByText('Planned leave rejected', { exact: true })).toBeVisible();
    const rejectedMail = await readMail(employee, requester.email, /^Planned leave rejected$/);
    expect(rejectedMail.Text).toContain(secondOwnUrl);
    expect(rejectedMail.Text).not.toContain(rejectionNote);
    await rejected.getByRole('link', { name: 'Open leave record', exact: true }).click();
    await expectLeaveDetails(
      employee,
      secondOwnUrl,
      employee.getByRole('dialog').getByText(rejectionNote, { exact: true }),
    );
  } finally {
    await Promise.all([employeeContext.close(), covererContext.close()]);
  }
});
