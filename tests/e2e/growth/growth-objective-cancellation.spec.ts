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
  organizationOrigin,
  personnelOrigin,
} from '../environment';
import { newAppContext, test, expect, type APIResponse, type BrowserContext } from '../fixtures';
import { expectNoHorizontalOverflow } from '../layout';
import { expectSaved, expectScreen } from '../readiness';

const execute = promisify(execFile);
type Schema = components['schemas'];

async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

async function csrf(context: BrowserContext) {
  const session = await body<{ csrfToken: string }>(
    await context.request.get(growthOrigin + '/api/session'),
  );
  return { 'X-CSRF-TOKEN': session.csrfToken };
}

test('An assigned assessor confirms objective cancellation from the Employee Inbox @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(180000);
  const stamp = Date.now();
  const directory = browserFixtureDirectory('objective-cancellation', stamp);
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Roadmap review ${stamp.toString(36)}`,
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
    const viewport = { width: 1440, height: 1000 };
    const staff = await newAppContext(browser, {
      storageState: ready.sessions.maintainer.path,
      viewport,
    });
    const assessor = await newAppContext(browser, {
      storageState: ready.sessions.owner.path,
      viewport,
    });
    try {
      const [asStaff, asAssessor] = await Promise.all([csrf(staff), csrf(assessor)]);
      const root = `/organizations/${ready.organizationSlug}`;
      const api = growthOrigin + '/api' + root;
      const people = api + '/personnel/people';
      const subject = (
        await body<Schema['PersonSummary'][]>(await assessor.request.get(people))
      ).find((person) => person.displayName === 'Review Alex Mentor')!;
      let reviewer = await body<Schema['PersonDetail']>(
        await assessor.request.post(people, {
          headers: asAssessor,
          data: { displayName: 'Morgan, roadmap assessor', contactEmail: null },
        }),
      );
      reviewer = await body<Schema['PersonDetail']>(
        await assessor.request.post(`${people}/${reviewer.slug}/apply`, {
          headers: asAssessor,
          data: { expectedVersion: reviewer.version },
        }),
      );
      await body(
        await assessor.request.put(`${people}/${reviewer.slug}/account`, {
          headers: asAssessor,
          data: { userId: ready.sessions.owner.userId, expectedVersion: reviewer.version },
        }),
      );

      const plan = await body<Schema['RoadmapDetail']>(
        await staff.request.post(api + '/growth/me/roadmap', { headers: asStaff }),
      );
      const assignments = `${api}/growth/mentoring/${subject.slug}/roadmaps/${plan.id}/assessors`;
      const current = await body<Schema['RoadmapAssessorSet']>(
        await assessor.request.get(assignments),
      );
      await body(
        await assessor.request.put(assignments, {
          headers: asAssessor,
          data: {
            userId: ready.sessions.owner.userId,
            isAssigned: true,
            expectedVersion: current.version,
          },
        }),
      );

      let objective = await body<Schema['RoadmapObjectiveDetail']>(
        await staff.request.post(`${api}/growth/me/roadmaps/${plan.id}/objectives`, {
          headers: asStaff,
        }),
      );
      const own = `${api}/growth/me/roadmap/objectives/${objective.slug}`;
      const title = 'Rehearse the legacy service rollback';
      const reason = 'The legacy service was retired, so a rehearsal is no longer needed.';
      objective = await body<Schema['RoadmapObjectiveDetail']>(
        await staff.request.put(own, {
          headers: asStaff,
          data: {
            expectedVersion: objective.version,
            content: {
              ...objective.content,
              title,
              activities: 'Run a rollback in the staging cluster.',
              evidenceExpectations: 'Record the steps and the recovery result.',
            },
          },
        }),
      );
      const requested = await body<Schema['ObjectiveReviewDetail']>(
        await staff.request.post(own + '/review/agreement', {
          headers: asStaff,
          data: { expectedVersion: 0, expectedObjectiveVersion: objective.version },
        }),
      );
      await body(
        await assessor.request.post(
          `${api}/growth/objective-reviews/${objective.slug}/agreement-decision`,
          {
            headers: asAssessor,
            data: {
              requestId: requested.agreementRequests[0].id,
              isAgreed: true,
              explanation: 'This covers the expected recovery exercise.',
              expectedVersion: requested.version,
              expectedAssignmentVersion: requested.assignmentVersion,
            },
          },
        ),
      );

      const employeePage = await staff.newPage();
      const ownUrl = `${growthOrigin}${root}/reviews/${objective.slug}?own=true`;
      await employeePage.goto(ownUrl);
      await expectScreen(
        employeePage,
        ownUrl,
        employeePage.getByRole('heading', { name: title, exact: true }),
      );
      const assessmentTab = employeePage.getByRole('tab', { name: 'Assessment', exact: true });
      await assessmentTab.click();
      await expect(assessmentTab).toHaveAttribute('aria-selected', 'true');
      const cancellation = employeePage.getByRole('region', {
        name: 'Objective cancellation',
        exact: true,
      });
      await cancellation.getByText('Request cancellation', { exact: true }).click();
      await cancellation
        .getByRole('textbox', { name: 'Reason for cancellation', exact: true })
        .fill(reason);
      await cancellation.getByRole('button', { name: 'Send request', exact: true }).click();
      await expectSaved(cancellation);
      await expect(
        cancellation.getByRole('button', { name: 'Withdraw cancellation request', exact: true }),
      ).toBeVisible();
      await expectNoHorizontalOverflow(employeePage);
      await employeePage.screenshot({
        path: info.outputPath('01-employee-cancellation-request.png'),
        fullPage: true,
        animations: 'disabled',
      });

      const reviewerPage = await assessor.newPage();
      const inboxUrl = employeeOrigin + root + '/inbox';
      await reviewerPage.goto(inboxUrl);
      const task = reviewerPage.getByRole('button', {
        name: new RegExp(`Review objective cancellation ${title}`),
      });
      await expectScreen(reviewerPage, inboxUrl, task);
      await task.click();
      const workspace = reviewerPage.getByRole('region', { name: 'Task workspace', exact: true });
      await expect(workspace.getByText(reason, { exact: true })).toBeVisible();
      const note = 'Confirmed after the service retirement was verified.';
      await workspace.getByRole('textbox', { name: 'Decision note', exact: true }).fill(note);
      await expectNoHorizontalOverflow(reviewerPage);
      await reviewerPage.screenshot({
        path: info.outputPath('02-assessor-inbox.png'),
        fullPage: true,
        animations: 'disabled',
      });
      const decision = reviewerPage.waitForResponse(
        (response) =>
          response.url().endsWith('/cancellation-decision') &&
          response.request().method() === 'POST',
      );
      await workspace.getByRole('button', { name: 'Confirm cancellation', exact: true }).click();
      expect((await decision).ok()).toBe(true);
      await expect(task).toHaveCount(0);

      await employeePage.reload();
      await expectScreen(
        employeePage,
        ownUrl,
        employeePage.getByRole('heading', { name: title, exact: true }),
      );
      await assessmentTab.click();
      await expect(assessmentTab).toHaveAttribute('aria-selected', 'true');
      await expect(cancellation.getByText(note, { exact: true })).toBeVisible();
      await expect(
        cancellation.getByText('Cancellation confirmed by Morgan, roadmap assessor', {
          exact: true,
        }),
      ).toBeVisible();
      await expect(cancellation.getByText(reason, { exact: true })).toBeVisible();
      await employeePage.screenshot({
        path: info.outputPath('03-cancelled-objective.png'),
        fullPage: true,
        animations: 'disabled',
      });
      await employeePage.setViewportSize({ width: 390, height: 844 });
      await expectNoHorizontalOverflow(employeePage);
      await employeePage.screenshot({
        path: info.outputPath('04-cancelled-objective-mobile.png'),
        fullPage: true,
        animations: 'disabled',
      });

      const stored = await body<Schema['RoadmapObjectiveDetail']>(await staff.request.get(own));
      expect(stored.state).toBe('cancelled');
      expect(stored.cancellationReason).toBe(reason);
      expect(stored.completedAt).toBeNull();
    } finally {
      await Promise.all([assessor.close(), staff.close()]);
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
});
