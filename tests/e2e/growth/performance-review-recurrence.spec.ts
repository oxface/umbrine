import { execFile } from 'node:child_process';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import { promisify } from 'node:util';
import type { components } from '../../../packages/api-client/src/generated/api';
import {
  browserFixtureDirectory,
  employeeOrigin,
  growthOrigin,
  hiringOrigin,
  mailOrigin,
  organizationOrigin,
  personnelOrigin,
} from '../environment';
import { expect, newAppContext, test, type APIResponse, type BrowserContext } from '../fixtures';
import { expectNoHorizontalOverflow } from '../layout';
import { readMail } from '../mail';
import { expectAddress, expectSaved, expectScreen, openPopup } from '../readiness';
import { transitionTimeout } from '../timeouts';

const execute = promisify(execFile);
type Schema = components['schemas'];

async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

test('Assigned HR sets a first review target and prepares it from the Inbox reminder @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(180000);
  const directory = browserFixtureDirectory('review-recurrence');
  const organizationName = `Review schedule ${Date.now().toString(36)}`;
  const contexts: BrowserContext[] = [];
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
        UMBRINE_REVIEW_ORGANIZATION_NAME: organizationName,
        UMBRINE_REVIEW_ORGANIZATION_ORIGIN: organizationOrigin,
        UMBRINE_REVIEW_PERSONNEL_ORIGIN: personnelOrigin,
        UMBRINE_REVIEW_HIRING_ORIGIN: hiringOrigin,
        UMBRINE_REVIEW_GROWTH_ORIGIN: growthOrigin,
        UMBRINE_REVIEW_IDENTITY_ORIGIN: process.env.UMBRINE_E2E_IDENTITY_ORIGIN,
      },
    });
    const ready = JSON.parse(await readFile(join(directory, 'ready.json'), 'utf8')) as {
      organizationSlug: string;
      sessions: Record<string, { path: string; userId: string }>;
    };
    for (const role of ['owner', 'reader', 'maintainer'])
      contexts.push(
        await newAppContext(browser, {
          storageState: ready.sessions[role].path,
          viewport:
            role === 'maintainer' ? { width: 390, height: 844 } : { width: 1440, height: 1000 },
        }),
      );

    const [admin, hr, employee] = contexts;
    const org = `/organizations/${ready.organizationSlug}`;
    const growthUrl = growthOrigin + org + '/performance-reviews';
    const api = growthOrigin + '/api' + org;
    const session = await body<{ csrfToken: string }>(
      await admin.request.get(growthOrigin + '/api/session'),
    );
    const headers = { 'X-CSRF-TOKEN': session.csrfToken };
    const employeeName = 'Review Alex Mentor';
    const people = await body<Schema['PersonSummary'][]>(
      await admin.request.get(api + '/personnel/people'),
    );
    const employeeSlug = people.find((person) => person.displayName === employeeName)!.slug;
    const personUrl = `${api}/personnel/people/${employeeSlug}`;
    const person = await body<Schema['PersonDetail']>(await admin.request.get(personUrl));
    await body(
      await admin.request.put(`${api}/business-grants/${ready.sessions.reader.userId}`, {
        headers,
        data: { permission: 'growth.review.prepare', isGranted: true, expectedVersion: 0 },
      }),
    );
    const reassigned = await body<Schema['PersonDetail']>(
      await admin.request.put(personUrl + '/responsible-hr', {
        headers,
        data: {
          expectedVersion: person.version,
          userId: ready.sessions.reader.userId,
          isAssigned: true,
        },
      }),
    );
    await body(
      await admin.request.put(personUrl + '/responsible-hr', {
        headers,
        data: {
          expectedVersion: reassigned.version,
          userId: ready.sessions.owner.userId,
          isAssigned: false,
        },
      }),
    );

    const hrPage = await hr.newPage();
    await hrPage.goto(growthUrl);
    const scheduleTab = hrPage.getByRole('tab', { name: 'Schedule', exact: true });
    await expectScreen(hrPage, growthUrl, scheduleTab);
    await scheduleTab.click();
    const schedule = hrPage.getByRole('table', { name: 'Review schedule', exact: true });
    await expect(schedule.getByText('No approved review yet', { exact: true })).toBeVisible();
    await expect(
      schedule.getByRole('columnheader', { name: 'Review target', exact: true }),
    ).toHaveCount(0);
    await hrPage.screenshot({ path: info.outputPath('review-history-tracking.png') });
    await schedule.getByRole('button', { name: employeeName, exact: true }).click();
    const tracking = hrPage.getByRole('dialog', { name: employeeName, exact: true });
    await expect(tracking.getByText('No approved review yet', { exact: true })).toBeVisible();
    await expect(tracking.getByLabel('First review target', { exact: true })).toHaveCount(0);
    await tracking.getByRole('button', { name: 'Close', exact: true }).click();
    await expect(tracking).toBeHidden();

    const adminPage = await admin.newPage();
    await adminPage.goto(growthUrl);
    const adminSchedule = adminPage.getByRole('tab', { name: 'Schedule', exact: true });
    await expectScreen(adminPage, growthUrl, adminSchedule);
    await adminSchedule.click();
    await adminPage.getByRole('button', { name: 'Recurrence settings', exact: true }).click();
    const settings = adminPage.getByRole('dialog', { name: 'Recurrence settings', exact: true });
    await settings.getByRole('checkbox', { name: 'Enable default cadence' }).click();
    await expect(
      settings.getByRole('spinbutton', { name: 'Review interval (months)' }),
    ).toHaveValue('12');
    await expect(
      settings.getByRole('spinbutton', { name: 'Preparation lead (months)' }),
    ).toHaveValue('1');
    await adminPage.screenshot({ path: info.outputPath('recurrence-settings.png') });
    await settings.getByRole('button', { name: 'Save settings', exact: true }).click();
    await expectSaved(adminPage);
    await expect(
      adminPage.getByText('There are no employees assigned to you for review preparation.'),
    ).toBeVisible();

    await hrPage.reload();
    await expectScreen(hrPage, growthUrl + '?section=schedule', schedule);
    await expect(
      schedule.getByRole('columnheader', { name: 'Review target', exact: true }),
    ).toBeVisible();
    await expect(schedule.getByText('Unscheduled', { exact: true })).toBeVisible();
    await expect(
      hrPage.getByRole('button', { name: 'Recurrence settings', exact: true }),
    ).toHaveCount(0);
    // A person link that spells a schedule cache kind still opens an ordinary unknown person.
    const collidingUrl =
      growthUrl + '?' + new URLSearchParams({ section: 'schedule', person: 'settings' });
    await hrPage.goto(collidingUrl);
    // The modal makes the route landmark inert, so wait on the address and the dialog's settled read.
    await expectAddress(hrPage, collidingUrl);
    const unknownPerson = hrPage.getByRole('dialog', { name: 'Review schedule', exact: true });
    await expect(
      unknownPerson.getByText('This Growth record is unavailable.', { exact: true }),
    ).toBeVisible({ timeout: transitionTimeout });
    await unknownPerson.getByRole('button', { name: 'Close', exact: true }).click();
    await expect(unknownPerson).toBeHidden();
    await expectScreen(hrPage, growthUrl + '?section=schedule', schedule);
    await expect(
      hrPage.getByText('Default every 12 mo. · Prepare 1 mo. before the target', { exact: true }),
    ).toBeVisible();
    await expect(schedule.getByText('Unscheduled', { exact: true })).toBeVisible();
    await schedule.getByRole('button', { name: employeeName, exact: true }).click();
    const record = hrPage.getByRole('dialog', { name: employeeName, exact: true });
    const targetOn = new Date(Date.now() - 2 * 86400000).toISOString().slice(0, 10);
    await record.getByLabel('First review target', { exact: true }).fill(targetOn);
    await record.getByRole('button', { name: 'Save target', exact: true }).click();
    await expectSaved(record);
    await expect(record.getByText('Overdue', { exact: true })).toBeVisible();
    await record.getByRole('button', { name: 'Close', exact: true }).click();
    await expect(record).toBeHidden();
    await expect(schedule.getByText('Overdue', { exact: true })).toBeVisible();
    await expectNoHorizontalOverflow(hrPage);
    await hrPage.screenshot({ path: info.outputPath('review-schedule.png') });

    const inboxUrl = employeeOrigin + org + '/inbox';
    const employeePage = await employee.newPage();
    await employeePage.goto(inboxUrl);
    const employeeInboxHeading = employeePage.getByRole('heading', { name: 'Inbox', exact: true });
    await expectScreen(employeePage, inboxUrl, employeeInboxHeading);
    await expect(
      employeePage.getByRole('button', { name: /Prepare performance review/ }),
    ).toHaveCount(0);

    const notificationsUrl = employeeOrigin + org + '/notifications';
    await employeePage.goto(notificationsUrl);
    const employeeEmpty = employeePage.getByText('You have no active notifications.', {
      exact: true,
    });
    await expectScreen(employeePage, notificationsUrl, employeeEmpty);
    await expectNoHorizontalOverflow(employeePage);
    const employeeSession = await body<{ csrfToken: string }>(
      await employee.request.get(employeeOrigin + '/api/session'),
    );
    const notificationsApi = `${api}/employee/notifications/growth`;
    const acknowledgement = {
      kind: 'PreparationDue',
      subjectId: person.id,
      occurrence: targetOn.replaceAll('-', ''),
    };
    expect(
      (
        await employee.request.put(notificationsApi + '/read', {
          headers: { 'X-CSRF-TOKEN': employeeSession.csrfToken },
          data: acknowledgement,
        })
      ).status(),
    ).toBe(404);

    const targetUrl =
      growthUrl + '?' + new URLSearchParams({ section: 'schedule', person: employeeSlug });
    const hrInbox = await hr.newPage();
    await hrInbox.goto(inboxUrl);
    await expectScreen(
      hrInbox,
      inboxUrl,
      hrInbox.getByRole('heading', { name: 'Inbox', exact: true }),
    );
    await openPopup(
      hrInbox.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
      hrInbox.getByRole('dialog'),
    );
    await hrInbox.getByRole('link', { name: 'Notifications', exact: true }).click();
    const notification = hrInbox.getByRole('listitem').filter({ hasText: employeeName });
    await expectScreen(hrInbox, notificationsUrl, notification);
    await expect(notification.getByText('Unread', { exact: true })).toBeVisible();
    const notificationLink = notification.getByRole('link', {
      name: 'Open review schedule',
      exact: true,
    });
    await expect(notificationLink).toHaveAttribute('href', targetUrl);
    await expectNoHorizontalOverflow(hrInbox);
    await hrInbox.screenshot({ path: info.outputPath('review-preparation-notification.png') });
    await hrInbox.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(hrInbox);
    await hrInbox.screenshot({ path: info.outputPath('review-preparation-mobile.png') });
    await hrInbox.setViewportSize({ width: 1440, height: 1000 });

    const subject = 'Performance review preparation due';
    const message = await readMail(
      hrInbox,
      'review-reader@example.test',
      /^Performance review preparation due$/,
    );
    expect(message.Text).toContain(organizationName);
    // The email carries the opaque person ID, never the name-derived slug.
    expect(message.Text).toContain(
      growthUrl + '?' + new URLSearchParams({ section: 'schedule', person: person.id }),
    );
    expect(message.Text).not.toContain(employeeSlug);
    const mailbox = await hr.newPage();
    await mailbox.goto(mailOrigin);
    await mailbox.getByText(subject, { exact: true }).click();
    await expect(mailbox.getByText(organizationName, { exact: false }).first()).toBeVisible();
    await mailbox.screenshot({ path: info.outputPath('review-preparation-email.png') });

    await notification.getByRole('button', { name: 'Mark as read', exact: true }).click();
    await expect(notification.getByText('Read', { exact: true })).toBeVisible();
    await hrInbox.reload();
    await expectScreen(hrInbox, notificationsUrl, notification.getByText('Read', { exact: true }));
    await hrInbox.screenshot({ path: info.outputPath('review-preparation-read.png') });
    await hrInbox.goto(inboxUrl);
    const reminder = hrInbox.getByRole('button', {
      name: /Prepare performance review.*Review Alex Mentor/,
    });
    await expectScreen(hrInbox, inboxUrl, reminder);
    await reminder.click();
    const scheduleLink = hrInbox.getByRole('link', { name: 'Open review schedule', exact: true });
    await expect(scheduleLink).toBeVisible();
    await hrInbox.screenshot({ path: info.outputPath('hr-inbox-reminder.png') });
    await expect(scheduleLink).toHaveAttribute('href', targetUrl);
    await hrInbox.goto(notificationsUrl);
    await expectScreen(hrInbox, notificationsUrl, notificationLink);
    await notificationLink.click();

    const handoff = hrInbox.getByRole('dialog', { name: employeeName, exact: true });
    await expectAddress(hrInbox, targetUrl);
    await expect(handoff).toBeVisible();
    await expect(handoff.getByText('Overdue', { exact: true })).toBeVisible();
    await hrInbox.screenshot({ path: info.outputPath('scheduled-review-handoff.png') });
    await handoff.getByRole('button', { name: 'Prepare review', exact: true }).click();
    await expectScreen(
      hrInbox,
      /\/performance-reviews\/[0-9a-f-]+$/,
      hrInbox.getByRole('tab', { name: 'Setup', exact: true }),
    );
    await expect(hrInbox.getByText('Preparation', { exact: true })).toBeVisible();
    await expectNoHorizontalOverflow(hrInbox);
    await hrInbox.screenshot({ path: info.outputPath('scheduled-review-draft.png') });

    await hrPage.reload();
    await expectScreen(hrPage, growthUrl + '?section=schedule', schedule);
    await expect(schedule.getByText('In preparation', { exact: true })).toBeVisible();
    await hrInbox.goto(inboxUrl);
    await expectScreen(
      hrInbox,
      inboxUrl,
      hrInbox.getByRole('heading', { name: 'Inbox', exact: true }),
    );
    await expect(
      hrInbox.getByRole('region', { name: 'Pending work' }).getByRole('status'),
    ).toBeVisible();
    await expect(reminder).toHaveCount(0);

    await hrInbox.goto(notificationsUrl);
    await expectScreen(
      hrInbox,
      notificationsUrl,
      hrInbox.getByText('You have no active notifications.', { exact: true }),
    );
  } finally {
    await Promise.all(contexts.map((context) => context.close()));
    await rm(directory, { recursive: true, force: true });
  }
});
