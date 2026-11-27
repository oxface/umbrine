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
import {
  expect,
  newAppContext,
  test,
  type APIResponse,
  type BrowserContext,
  type Page,
} from '../fixtures';
import { expectNoHorizontalOverflow } from '../layout';
import { readMail } from '../mail';
import { expectScreen } from '../readiness';

const execute = promisify(execFile);
type Schema = components['schemas'];
type Review = Schema['ObjectiveReviewDetail'];

async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

async function headers(context: BrowserContext) {
  const session = await body<{ csrfToken: string }>(
    await context.request.get(growthOrigin + '/api/session'),
  );
  return { 'X-CSRF-TOKEN': session.csrfToken };
}

test('Objective notices follow agreement, completion, return and resubmission @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(180000);
  const directory = browserFixtureDirectory('objective-notices');
  const contexts: BrowserContext[] = [];
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Objective handoffs ${Date.now().toString(36)}`,
        UMBRINE_REVIEW_ORGANIZATION_ORIGIN: organizationOrigin,
        UMBRINE_REVIEW_PERSONNEL_ORIGIN: personnelOrigin,
        UMBRINE_REVIEW_HIRING_ORIGIN: hiringOrigin,
        UMBRINE_REVIEW_GROWTH_ORIGIN: growthOrigin,
        UMBRINE_REVIEW_IDENTITY_ORIGIN: process.env.UMBRINE_E2E_IDENTITY_ORIGIN,
      },
    });
    const ready = JSON.parse(await readFile(join(directory, 'ready.json'), 'utf8')) as {
      organizationSlug: string;
      sessions: Record<'owner' | 'maintainer', { path: string; userId: string }>;
    };
    const { owner, maintainer } = ready.sessions;
    for (const role of [owner, maintainer])
      contexts.push(
        await newAppContext(browser, {
          storageState: role.path,
          viewport:
            role === maintainer ? { width: 390, height: 844 } : { width: 1440, height: 1000 },
        }),
      );

    const [assessor, employee] = contexts;
    const assessorHeaders = await headers(assessor);
    const employeeHeaders = await headers(employee);
    const root = '/organizations/' + ready.organizationSlug;
    const api = growthOrigin + '/api' + root;
    const notificationsUrl = employeeOrigin + root + '/notifications';
    const people = await body<Schema['PersonSummary'][]>(
      await assessor.request.get(api + '/personnel/people'),
    );
    const employeePerson = people.find((person) => person.displayName === 'Review Alex Mentor')!;
    const newAssessor = await body<Schema['PersonDetail']>(
      await assessor.request.post(api + '/personnel/people', {
        headers: assessorHeaders,
        data: { displayName: 'Objective assessor', contactEmail: null },
      }),
    );
    const assessorPath = `${api}/personnel/people/${newAssessor.slug}`;
    const applied = await body<Schema['PersonDetail']>(
      await assessor.request.post(assessorPath + '/apply', {
        headers: assessorHeaders,
        data: { expectedVersion: newAssessor.version },
      }),
    );
    await body(
      await assessor.request.put(assessorPath + '/account', {
        headers: assessorHeaders,
        data: { userId: owner.userId, expectedVersion: applied.version },
      }),
    );
    const roadmap = await body<Schema['RoadmapDetail']>(
      await employee.request.post(api + '/growth/me/roadmap', {
        headers: employeeHeaders,
      }),
    );
    const assignmentsPath = `${api}/growth/mentoring/${employeePerson.slug}/roadmaps/${roadmap.id}/assessors`;
    const assignments = await body<Schema['RoadmapAssessorSet']>(
      await assessor.request.get(assignmentsPath),
    );
    await body(
      await assessor.request.put(assignmentsPath, {
        headers: assessorHeaders,
        data: { userId: owner.userId, isAssigned: true, expectedVersion: assignments.version },
      }),
    );

    const draft = await body<Schema['RoadmapObjectiveDetail']>(
      await employee.request.post(`${api}/growth/me/roadmaps/${roadmap.id}/objectives`, {
        headers: employeeHeaders,
      }),
    );
    const objectivePath = `${api}/growth/me/roadmap/objectives/${draft.slug}`;
    const title = 'Practice service recovery';
    const objective = await body<Schema['RoadmapObjectiveDetail']>(
      await employee.request.put(objectivePath, {
        headers: employeeHeaders,
        data: {
          expectedVersion: draft.version,
          content: {
            ...draft.content,
            title,
            activities: 'Rehearse recovery and document the expected result.',
            evidenceExpectations: 'Describe the recovery exercise.',
          },
        },
      }),
    );
    const ownReview = objectivePath + '/review';
    const assignedReview = `${api}/growth/objective-reviews/${objective.slug}`;
    const assignedUrl = `${growthOrigin}${root}/reviews/${objective.slug}`;
    const ownUrl = assignedUrl + '?own=true';
    const empty = (page: Page) =>
      page.getByText('You have no active notifications.', { exact: true });
    const card = (page: Page) => page.getByRole('listitem').filter({ hasText: title });
    const assessorPage = await assessor.newPage();
    const employeePage = await employee.newPage();
    await assessorPage.goto(notificationsUrl);
    await expectScreen(assessorPage, notificationsUrl, empty(assessorPage));

    const first = await body<Review>(await employee.request.get(ownReview));
    const requestAgreement = (version: Review['version']) =>
      employee.request.post(ownReview + '/agreement', {
        headers: employeeHeaders,
        data: { expectedVersion: version, expectedObjectiveVersion: objective.version },
      });
    const pending = await body<Review>(await requestAgreement(first.version));
    await assessorPage.reload();
    await expectScreen(
      assessorPage,
      notificationsUrl,
      card(assessorPage).getByText('Review objective agreement', { exact: true }),
    );
    const agreementMail = await readMail(
      assessorPage,
      'review-owner@example.test',
      /^Objective agreement requested$/,
    );
    expect(agreementMail.Text).toContain(assignedUrl);
    await assessorPage.screenshot({
      path: info.outputPath('objective-agreement-notification.png'),
      animations: 'disabled',
    });
    await card(assessorPage)
      .getByRole('link', { name: 'Open objective review', exact: true })
      .click();
    await expectScreen(
      assessorPage,
      assignedUrl,
      assessorPage.getByRole('tab', { name: 'Assessment', exact: true }),
    );

    const decideAgreement = (review: Review, isAgreed: boolean) =>
      assessor.request.post(assignedReview + '/agreement-decision', {
        headers: assessorHeaders,
        data: {
          requestId: review.agreementRequests.at(-1)!.id,
          expectedVersion: review.version,
          expectedAssignmentVersion: review.assignmentVersion,
          isAgreed,
          explanation: isAgreed ? 'Agreed scope.' : 'Clarify the rehearsal outcomes.',
        },
      });
    const returnedAgreement = await body<Review>(await decideAgreement(pending, false));
    await employeePage.goto(notificationsUrl);
    await expectScreen(
      employeePage,
      notificationsUrl,
      card(employeePage).getByText('Revise returned objective agreement', { exact: true }),
    );
    const agreementReturn = await readMail(
      employeePage,
      'review-maintainer@example.test',
      /^Objective agreement returned$/,
    );
    expect(agreementReturn.Text).toContain(ownUrl);
    expect(agreementReturn.Text).not.toContain('Clarify the rehearsal outcomes.');
    const requestedAgain = await body<Review>(await requestAgreement(returnedAgreement.version));
    const agreed = await body<Review>(await decideAgreement(requestedAgain, true));

    const description = 'Private completion description with rehearsal evidence.';
    const saveDraft = (version: Review['claimDraft']['version'], text: string) =>
      employee.request.put(ownReview + '/claim-draft', {
        headers: employeeHeaders,
        data: { expectedVersion: version, description: text, progressKeys: [] },
      });
    const submitClaim = (review: Review) =>
      employee.request.post(ownReview + '/claims', {
        headers: employeeHeaders,
        data: {
          expectedVersion: review.version,
          expectedDraftVersion: review.claimDraft.version,
          expectedObjectiveVersion: objective.version,
        },
      });
    const saved = await body<Review>(await saveDraft(agreed.claimDraft.version, description));
    await assessorPage.goto(notificationsUrl);
    await expectScreen(assessorPage, notificationsUrl, empty(assessorPage));

    const submitted = await body<Review>(await submitClaim(saved));
    await assessorPage.reload();
    await expectScreen(
      assessorPage,
      notificationsUrl,
      card(assessorPage).getByText('Review completion claim', { exact: true }),
    );
    const claimMail = await readMail(
      assessorPage,
      'review-owner@example.test',
      /^Objective completion claim submitted$/,
    );
    expect(claimMail.Text).toContain(assignedUrl);
    expect(claimMail.Text).not.toContain(description);
    await assessorPage.screenshot({
      path: info.outputPath('objective-claim-notification.png'),
      animations: 'disabled',
    });
    await card(assessorPage).getByRole('button', { name: 'Mark as read', exact: true }).click();
    await expect(card(assessorPage).getByText('Read', { exact: true })).toBeVisible();

    const returnReason = 'Explain what you verified during the exercise.';
    const returned = await body<Review>(
      await assessor.request.post(assignedReview + '/claim-decision', {
        headers: assessorHeaders,
        data: {
          submissionId: submitted.currentSubmissionId,
          isAccepted: false,
          explanation: returnReason,
          findings: [],
          retainedFindingIds: [],
          expectedVersion: submitted.version,
          expectedAssignmentVersion: submitted.assignmentVersion,
        },
      }),
    );
    await assessorPage.reload();
    await expectScreen(assessorPage, notificationsUrl, empty(assessorPage));
    await employeePage.reload();
    await expectScreen(
      employeePage,
      notificationsUrl,
      card(employeePage).getByText('Revise returned claim', { exact: true }),
    );
    const revisionMail = await readMail(
      employeePage,
      'review-maintainer@example.test',
      /^Objective completion claim returned$/,
    );
    expect(revisionMail.Text).toContain(ownUrl);
    expect(revisionMail.Text).not.toContain(returnReason);
    await expectNoHorizontalOverflow(employeePage);
    await employeePage.screenshot({
      path: info.outputPath('objective-returned-notification.png'),
      animations: 'disabled',
    });

    const mailbox = await employee.newPage();
    await mailbox.goto(mailOrigin);
    await mailbox.getByText('Objective completion claim returned', { exact: true }).click();
    await expect(
      mailbox.getByText('Open your objective in Umbrine:', { exact: false }).first(),
    ).toBeVisible();
    await mailbox.screenshot({
      path: info.outputPath('objective-returned-email.png'),
      animations: 'disabled',
    });
    await mailbox.close();

    await card(employeePage)
      .getByRole('link', { name: 'Open your objective', exact: true })
      .click();
    await expectScreen(
      employeePage,
      ownUrl,
      employeePage.getByRole('tab', { name: 'Assessment', exact: true }),
    );
    await expect(employeePage.getByRole('alert').filter({ hasText: returnReason })).toBeVisible();
    const revised = await body<Review>(
      await saveDraft(returned.claimDraft.version, 'Included the verification steps.'),
    );
    await body(await submitClaim(revised));

    await employeePage.goto(notificationsUrl);
    await expectScreen(employeePage, notificationsUrl, empty(employeePage));
    await assessorPage.reload();
    await expectScreen(
      assessorPage,
      notificationsUrl,
      card(assessorPage).getByText('Unread', { exact: true }),
    );
  } finally {
    await Promise.all(contexts.map((context) => context.close()));
    await rm(directory, { recursive: true, force: true });
  }
});
