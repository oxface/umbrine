import { readMail } from '../mail';
import { execFile } from 'node:child_process';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import { promisify } from 'node:util';
import {
  browserFixtureDirectory,
  employeeOrigin,
  growthOrigin,
  hiringOrigin,
  organizationOrigin,
  personnelOrigin,
} from '../environment';
import { expect, newAppContext, test, type BrowserContext } from '../fixtures';
import { expectNoHorizontalOverflow } from '../layout';
import { expectSaved, expectScreen, openPopup } from '../readiness';

const execute = promisify(execFile);

test('Employee requests a performance review and assigned HR prepares it @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(180000);
  const directory = browserFixtureDirectory('employee-review-requests');
  const contexts: BrowserContext[] = [];
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Review requests ${Date.now()}`,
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
    for (const role of ['owner', 'maintainer', 'reader'])
      contexts.push(
        await newAppContext(browser, {
          storageState: ready.sessions[role].path,
          viewport:
            role === 'maintainer' ? { width: 390, height: 844 } : { width: 1440, height: 1000 },
        }),
      );

    const [hr, employee, unassigned] = contexts;
    const org = `/organizations/${ready.organizationSlug}`;
    const hrUrl = growthOrigin + org + '/performance-reviews';
    const employeeUrl = employeeOrigin + org + '/performance-reviews';
    const session = await hr.request.get(growthOrigin + '/api/session');
    expect(session.ok()).toBe(true);
    const { csrfToken } = (await session.json()) as { csrfToken: string };
    const grant = await hr.request.put(
      `${growthOrigin}/api${org}/business-grants/${ready.sessions.reader.userId}`,
      {
        headers: { 'X-CSRF-TOKEN': csrfToken },
        data: { permission: 'growth.review.prepare', isGranted: true, expectedVersion: 0 },
      },
    );
    expect(grant.ok(), await grant.text()).toBe(true);

    const employeePage = await employee.newPage();
    await employeePage.goto(employeeOrigin + org + '/inbox');
    await openPopup(
      employeePage.getByRole('button', {
        name: 'Open navigation',
        exact: true,
        includeHidden: true,
      }),
      employeePage.getByRole('dialog'),
    );
    await employeePage.getByRole('link', { name: 'Performance reviews', exact: true }).click();
    const employeeHeading = employeePage.getByRole('heading', { name: 'Performance reviews' });
    await expectScreen(employeePage, employeeUrl, employeeHeading);
    const request = employeePage.getByRole('button', { name: 'Request a review', exact: true });
    await request.click();
    const composer = employeePage.getByRole('dialog', { name: 'Request a review' });
    const note = 'I’d like feedback on the incident response and handover work I led this quarter.';
    await composer.getByRole('textbox', { name: 'Note to HR (optional)' }).fill(note);
    await expectNoHorizontalOverflow(employeePage);
    await employeePage.screenshot({ path: info.outputPath('employee-request.png') });
    await composer.getByRole('button', { name: 'Send request' }).click();
    await expectSaved(employeePage);
    const employeeRecord = employeePage.getByRole('main').getByRole('article');
    await expect(employeeRecord.getByText('Awaiting HR', { exact: true })).toBeVisible();
    await expect(request).toBeDisabled();

    const unassignedPage = await unassigned.newPage();
    await unassignedPage.goto(hrUrl);
    const unassignedRequests = unassignedPage.getByRole('tab', { name: 'Requests', exact: true });
    await expectScreen(unassignedPage, hrUrl, unassignedRequests);
    await unassignedRequests.click();
    await expect(
      unassignedPage.getByText('There are no requests from your assigned employees.'),
    ).toBeVisible();

    const hrPage = await hr.newPage();
    const noticesUrl = employeeOrigin + org + '/notifications';
    await hrPage.goto(noticesUrl);
    const requested = hrPage.getByText('Performance review requested', { exact: true });
    await expectScreen(hrPage, noticesUrl, requested);
    const assignedRequests = hrPage.getByRole('link', {
      name: 'Open assigned requests',
      exact: true,
    });
    const requestMail = await readMail(
      hrPage,
      'review-owner@example.test',
      /^Performance review requested$/,
    );
    expect(requestMail.Text).not.toContain(note);
    expect(requestMail.Text).toContain(hrUrl + '?section=requests');
    await assignedRequests.click();
    const requests = hrPage.getByRole('tab', { name: 'Requests', exact: true });
    await expectScreen(hrPage, hrUrl + '?section=requests', requests);
    const queue = hrPage.getByRole('table', { name: 'Assigned review requests' });
    const item = queue.getByRole('button', { name: 'Review Alex Mentor', exact: true });
    await expect(queue.getByText('Awaiting HR', { exact: true })).toBeVisible();
    await hrPage.screenshot({ path: info.outputPath('assigned-hr-queue.png') });
    await item.click();
    const handoff = hrPage.getByRole('dialog', { name: 'Review Alex Mentor' });
    await expect(handoff.getByText(note, { exact: true })).toBeVisible();
    await hrPage.screenshot({ path: info.outputPath('assigned-hr-request.png') });
    await handoff.getByRole('button', { name: 'Prepare review', exact: true }).click();

    const preparation = hrPage.getByRole('tab', { name: 'Setup', exact: true });
    await expectScreen(hrPage, /\/performance-reviews\/[0-9a-f-]+$/, preparation);
    await expect(preparation).toHaveAttribute('aria-selected', 'true');
    const title = hrPage.getByRole('textbox', { name: 'Title', exact: true });
    await expect(title).toHaveValue(/Review Alex Mentor/);
    await expect(hrPage.getByRole('textbox', { name: 'Reason', exact: true })).toHaveValue('');
    await title.fill('Quarterly performance review · Alex Mentor');
    await expectSaved(hrPage.getByRole('tabpanel', { name: 'Setup', exact: true }));
    await expect(
      hrPage.getByRole('heading', {
        name: 'Quarterly performance review · Alex Mentor',
        exact: true,
      }),
    ).toBeVisible();
    await expect(hrPage.getByText('Preparation', { exact: true })).toBeVisible();
    await expectNoHorizontalOverflow(hrPage);
    await hrPage.screenshot({ path: info.outputPath('hr-preparation.png') });

    await employeePage.goto(noticesUrl);
    const response = employeePage.getByText('Performance review request is in preparation', {
      exact: true,
    });
    await expectScreen(employeePage, noticesUrl, response);
    const responseMail = await readMail(
      employeePage,
      'review-maintainer@example.test',
      /^Performance review request is in preparation$/,
    );
    expect(responseMail.Text).toContain(employeeUrl);
    expect(responseMail.Text).not.toContain(note);
    await employeePage.screenshot({
      path: info.outputPath('employee-request-notification.png'),
      animations: 'disabled',
    });
    await employeePage
      .getByRole('link', { name: 'Open your review requests', exact: true })
      .click();
    await expectScreen(employeePage, employeeUrl, employeeHeading);
    await expect(employeeRecord.getByText('In preparation', { exact: true })).toBeVisible();
    await expect(employeeRecord.getByText(note, { exact: true })).toBeVisible();
    await employeePage.screenshot({ path: info.outputPath('employee-request-status.png') });
  } finally {
    await Promise.all(contexts.map((context) => context.close()));
    await rm(directory, { recursive: true, force: true });
  }
});
