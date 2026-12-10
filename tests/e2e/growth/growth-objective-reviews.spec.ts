import { expectScreen, openPopup } from '../readiness';
import {
  newAppContext,
  test,
  expect,
  type APIResponse,
  type BrowserContext,
  type Locator,
  type Page,
} from '../fixtures';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import {
  browserFixtureDirectory,
  growthOrigin,
  employeeOrigin,
  organizationOrigin,
  personnelOrigin,
  hiringOrigin,
} from '../environment';
import { expectNoHorizontalOverflow } from '../layout';
import { fundOrganization } from '../workforce';
import type { components } from '../../../packages/api-client/src/generated/api';
type Schema = components['schemas'];
const execute = promisify(execFile);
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

// Uses the ordinary overlay forms; execution remains part of the selected browser journey.
async function attachCoverage(panel: Locator, instruction: string) {
  await panel.getByRole('button', { name: 'Check coverage', exact: true }).click();
  const assistant = panel.getByRole('region', { name: 'Drafting assistant', exact: true });
  await assistant.getByRole('textbox', { name: 'Instructions', exact: true }).fill(instruction);
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(assistant.getByText('Needs evidence', { exact: true }).first()).toBeVisible();
  await assistant
    .getByRole('checkbox', { name: 'Attach coverage to the objective', exact: true })
    .check();
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(assistant.getByRole('button', { name: 'Apply proposal', exact: true })).toHaveCount(
    0,
  );
}

async function recordFinding(
  review: Locator,
  requirement: string,
  explanation: string,
  evidence: string[],
) {
  const row = review.getByRole('row').filter({ hasText: requirement });
  await row
    .getByRole('combobox', { name: `Outcome: ${requirement}`, exact: true })
    .fill('Demonstrated');
  await review.page().getByRole('option', { name: 'Demonstrated', exact: true }).click();
  await row
    .getByRole('textbox', { name: `Finding explanation: ${requirement}`, exact: true })
    .fill(explanation);
  await row.getByRole('button', { name: /Evidence/ }).click();
  const panel = review.page().getByRole('dialog', { name: 'Supporting evidence', exact: true });
  for (const name of evidence) await panel.getByRole('checkbox', { name, exact: true }).check();
  await panel.getByRole('button', { name: 'Close', exact: true }).click();
}

test('Objective agreement and completion retain partial findings through return and resubmission with a scoped specialist @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(240000);
  const stamp = Date.now();
  const directory = browserFixtureDirectory('objective-reviews', stamp);
  const contexts: BrowserContext[] = [];
  let unblockDraft = () => {};
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Objective reviews ${stamp}`,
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
    await fundOrganization(browser, ready.organizationSlug);
    for (const role of ['owner', 'maintainer', 'reader'])
      contexts.push(
        await newAppContext(browser, {
          storageState: ready.sessions[role].path,

          viewport: { width: 1440, height: 1000 },
        }),
      );
    const [owner, employee, specialist] = contexts;
    const ownerHeaders = await headers(owner);
    const employeeHeaders = await headers(employee);
    const root = `/organizations/${ready.organizationSlug}`;
    const api = `${growthOrigin}/api${root}`;
    const people = await body<Schema['PersonSummary'][]>(
      await owner.request.get(api + '/personnel/people'),
    );
    const subject = people.find((person) => person.displayName === 'Review Alex Mentor')!;
    let person = await body<Schema['PersonDetail']>(
      await owner.request.post(api + '/personnel/people', {
        headers: ownerHeaders,
        data: { displayName: 'Review specialist', contactEmail: null },
      }),
    );
    person = await body<Schema['PersonDetail']>(
      await owner.request.post(`${api}/personnel/people/${person.slug}/apply`, {
        headers: ownerHeaders,
        data: { expectedVersion: person.version },
      }),
    );
    await body(
      await owner.request.put(`${api}/personnel/people/${person.slug}/account`, {
        headers: ownerHeaders,
        data: { userId: ready.sessions.reader.userId, expectedVersion: person.version },
      }),
    );
    await body(
      await owner.request.put(`${api}/business-grants/${ready.sessions.reader.userId}`, {
        headers: ownerHeaders,
        data: {
          permission: 'growth.objective.approve-assigned',
          isGranted: true,
          expectedVersion: 0,
        },
      }),
    );
    const createdPlan = await body<Schema['RoadmapDetail']>(
      await employee.request.post(api + '/growth/me/roadmap', { headers: employeeHeaders }),
    );
    let skill = await body<Schema['SkillDetail']>(
      await employee.request.post(api + '/growth/skills', { headers: employeeHeaders }),
    );
    skill = await body<Schema['SkillDetail']>(
      await employee.request.put(`${api}/growth/skills/${skill.slug}/draft`, {
        headers: employeeHeaders,
        data: {
          expectedVersion: skill.version,
          content: {
            name: 'Safe rollback',
            description: '',
            sourceText: '',
            levels: [
              {
                key: 'basic',
                label: 'Basic',
                description: 'Explain and demonstrate rollback.',
                points: [
                  { key: 'theory', description: 'Explain rollback', requiredXp: null },
                  { key: 'practical', description: 'Demonstrate rollback', requiredXp: null },
                ],
              },
            ],
          },
        },
      }),
    );
    await body(
      await employee.request.post(`${api}/growth/skills/${skill.slug}/publish`, {
        headers: employeeHeaders,
        data: { expectedVersion: skill.version },
      }),
    );
    let objective = await body<Schema['RoadmapObjectiveDetail']>(
      await employee.request.post(`${api}/growth/me/roadmaps/${createdPlan.id}/objectives`, {
        headers: employeeHeaders,
      }),
    );
    objective = await body<Schema['RoadmapObjectiveDetail']>(
      await employee.request.put(`${api}/growth/me/roadmap/objectives/${objective.slug}`, {
        headers: employeeHeaders,
        data: {
          expectedVersion: objective.version,
          content: {
            ...objective.content,
            title: 'Practice safe rollback',
            activities: 'Explain rollback preparation and demonstrate a tested rollback.',
            evidenceExpectations: 'Written explanation and test output.',
            requirements: [
              { skillSlug: skill.slug, revision: 1, levelKey: 'basic', pointKey: 'theory' },
              { skillSlug: skill.slug, revision: 1, levelKey: 'basic', pointKey: 'practical' },
            ],
            progress: [
              {
                key: 'theory',
                recordedOn: '2026-11-01',
                notes: 'Written explanation',
                evidence: [
                  {
                    label: 'Explanation',
                    url: null,
                    suppliedText: 'Rollback preparation and verification.',
                  },
                ],
              },
              {
                key: 'practical',
                recordedOn: '2026-11-02',
                notes: 'Tested rollback',
                evidence: [
                  {
                    label: 'Test output',
                    url: 'https://example.test/rollback',
                    suppliedText: 'Rollback succeeded and health checks passed.',
                  },
                ],
              },
            ],
          },
        },
      }),
    );
    const coordinator = await owner.newPage();
    await coordinator.goto(growthOrigin + root + '/mentoring');
    await coordinator.getByLabel('Search people').fill('Review Alex Mentor');
    await coordinator
      .getByRole('button', { name: 'Manage participants for Review Alex Mentor', exact: true })
      .click();
    const assignments = coordinator.getByRole('dialog', {
      name: 'Review Alex Mentor',
      exact: true,
    });
    await assignments.getByRole('tab', { name: 'Roadmap assessors', exact: true }).click();
    const assignmentForm = assignments
      .locator('form')
      .filter({ has: coordinator.getByRole('combobox', { name: 'Choose assessor', exact: true }) });
    await assignmentForm
      .getByRole('combobox', { name: 'Choose assessor', exact: true })
      .fill('Review specialist');
    await coordinator.getByRole('option', { name: 'Review specialist', exact: true }).click();
    await assignmentForm.getByRole('button', { name: 'Assign', exact: true }).click();
    await expect(
      assignments.getByRole('listitem').filter({ hasText: 'Review specialist' }),
    ).toBeVisible();
    await assignments.getByText('Assessor history', { exact: true }).click();
    // History rows are summaries; the assessor snapshot loads when the latest change is expanded.
    const latestAssessorChange = assignments.getByRole('article').first();
    await latestAssessorChange
      .locator('summary')
      .filter({ hasText: 'View saved assignment' })
      .click();
    await expect(latestAssessorChange).toContainText('Review specialist');
    const employeePage = await employee.newPage();
    await employeePage.goto(
      growthOrigin + root + `/roadmap?tab=objectives&objective=${objective.slug}`,
    );
    const own = employeePage.getByRole('dialog', { name: objective.content.title, exact: true });
    await own.getByRole('tab', { name: 'Assessment', exact: true }).click();
    await own.getByRole('button', { name: 'Request agreement', exact: true }).click();
    await expect(own.getByText('Agreement requested', { exact: true })).toBeVisible();
    const inboxUrl = employeeOrigin + root + '/inbox';
    const expectEmptyInbox = (page: Page) =>
      expectScreen(page, inboxUrl, page.getByText('You have no pending work.', { exact: true }));
    const reviewerPage = await specialist.newPage();
    await reviewerPage.goto(growthOrigin + root + '/reviews');
    await openPopup(
      reviewerPage.getByRole('button', { name: 'Apps', exact: true, includeHidden: true }),
      reviewerPage.getByRole('menu', { name: 'Apps', exact: true }),
    );
    await reviewerPage.getByRole('menuitem', { name: 'Employee', exact: true }).click();
    const openInbox = reviewerPage.getByRole('link', { name: 'Open Inbox', exact: true });
    await expectScreen(reviewerPage, employeeOrigin + root + '/home', openInbox);
    await openInbox.click();
    const pending = reviewerPage.getByRole('region', { name: 'Pending work', exact: true });
    const assessmentTask = reviewerPage.getByRole('region', {
      name: 'Task workspace',
      exact: true,
    });
    const agreementCard = pending.getByRole('button', {
      name: /Review objective agreement Practice safe rollback/,
    });
    const assignedReviewUrl = growthOrigin + root + `/reviews/${objective.slug}`;
    await expectScreen(reviewerPage, inboxUrl, agreementCard);
    const assessorsUrl = `${api}/growth/mentoring/${subject.slug}/roadmaps/${createdPlan.id}/assessors`;
    const currentAssessors = await body<Schema['RoadmapAssessorSet']>(
      await owner.request.get(assessorsUrl),
    );
    const unassigned = await body<Schema['RoadmapAssessorSet']>(
      await owner.request.put(assessorsUrl, {
        headers: ownerHeaders,
        data: {
          userId: ready.sessions.reader.userId,
          isAssigned: false,
          expectedVersion: currentAssessors.version,
        },
      }),
    );
    await agreementCard.click();
    await expect(assessmentTask.getByText('This item is no longer pending for you.')).toBeVisible();
    await expect(assessmentTask.getByRole('button', { name: 'Agree', exact: true })).toHaveCount(0);
    await expect(agreementCard).toHaveCount(0);
    await body(
      await owner.request.put(assessorsUrl, {
        headers: ownerHeaders,
        data: {
          userId: ready.sessions.reader.userId,
          isAssigned: true,
          expectedVersion: unassigned.version,
        },
      }),
    );
    await reviewerPage.reload();
    await agreementCard.click();
    const decisionExplanation = assessmentTask.getByRole('textbox', {
      name: 'Assessment explanation',
      exact: true,
    });
    await expectScreen(reviewerPage, inboxUrl, decisionExplanation);
    await expect(agreementCard).toHaveAttribute('aria-pressed', 'true');
    await expect(pending).toBeVisible();
    await expect(reviewerPage.getByRole('dialog')).toHaveCount(0);
    await expectNoHorizontalOverflow(reviewerPage);
    const inboxHeading = reviewerPage.getByRole('heading', { name: 'Inbox', exact: true });
    await expect
      .poll(
        async () => {
          const heading = await inboxHeading.boundingBox();
          const card = await agreementCard.boundingBox();
          return heading && card ? card.y - (heading.y + heading.height) : 0;
        },
        { message: 'Inbox title-to-content gap in CSS pixels' },
      )
      .toBeGreaterThanOrEqual(24);
    await reviewerPage.screenshot({
      path: info.outputPath('employee-inbox-split-desktop.png'),
      fullPage: true,
    });
    await decisionExplanation.fill('The activities and evidence expectations are agreed.');
    await assessmentTask.getByRole('button', { name: 'Agree', exact: true }).click();
    await expect(reviewerPage.getByText('Agreed', { exact: true })).toBeVisible();
    await expectEmptyInbox(reviewerPage);
    expect(
      (await specialist.request.get(`${api}/growth/shared-roadmaps/${subject.slug}`)).status(),
    ).toBe(200);
    await own.getByRole('button', { name: 'Refresh', exact: true }).click();
    await expect(own.getByRole('region', { name: 'Completion draft', exact: true })).toBeVisible();
    await own
      .getByRole('textbox', { name: 'Completion description', exact: true })
      .fill('I explained rollback preparation and verification.');
    await expect(own.getByRole('button', { name: 'Submit', exact: true })).toBeEnabled();
    await expect(
      own.getByRole('textbox', { name: 'Completion description', exact: true }),
    ).toBeFocused();
    await own
      .getByRole('checkbox', { name: '2026-11-01 · Written explanation', exact: true })
      .check();
    await expect(own.getByRole('button', { name: 'Submit', exact: true })).toBeEnabled();
    await attachCoverage(own, 'Private employee coverage instruction');
    await expect(own.locator('summary').filter({ hasText: 'Coverage report' })).toHaveCount(1);
    await expect(own.getByRole('button', { name: 'Submit', exact: true })).toBeEnabled();
    await own.getByRole('button', { name: 'Submit', exact: true }).click();
    await expect(own.getByText('Completion submitted', { exact: true })).toBeVisible();
    // Reopen to load the work submitted after the inbox's empty state was rendered.
    await reviewerPage.reload();
    const claimCard = pending.getByRole('button', {
      name: /Review completion claim Practice safe rollback/,
    });
    await claimCard.click();
    await expectScreen(reviewerPage, inboxUrl, decisionExplanation);
    const [fullObjective] = await Promise.all([
      specialist.waitForEvent('page'),
      assessmentTask.getByRole('link', { name: /Open full objective in Growth/ }).click(),
    ]);
    const fullReview = fullObjective.getByRole('main');
    const fullAssessment = fullReview.getByRole('tab', { name: 'Assessment', exact: true });
    await expectScreen(fullObjective, assignedReviewUrl, fullAssessment);
    await fullAssessment.click();
    await attachCoverage(fullReview, 'Private specialist coverage instruction');
    await expect(fullReview.getByRole('button', { name: 'Accept', exact: true })).toBeDisabled();
    await fullObjective.close();
    await expectScreen(reviewerPage, inboxUrl, decisionExplanation);
    const attachedReports = await body<Schema['AppliedObjectiveAssistance'][]>(
      await specialist.request.get(
        `${api}/growth/objective-reviews/${objective.slug}/assistance/results`,
      ),
    );
    expect(attachedReports).toHaveLength(2);
    expect(JSON.stringify(attachedReports)).not.toContain('Private employee coverage instruction');
    expect(JSON.stringify(attachedReports)).not.toContain(
      'Private specialist coverage instruction',
    );

    await assessmentTask
      .getByRole('textbox', { name: 'Assessment explanation', exact: true })
      .fill('Theory is demonstrated. Add practical test evidence.');
    await recordFinding(
      assessmentTask,
      'Safe rollback · Basic · Explain rollback',
      'The explanation covers preparation and verification.',
      ['Explanation', 'Completion description', 'Progress notes: Written explanation'],
    );
    await assessmentTask.getByRole('button', { name: 'Return', exact: true }).click();
    await expect(reviewerPage.getByText('Completion returned', { exact: true })).toBeVisible();
    await expectEmptyInbox(reviewerPage);
    await own.getByRole('button', { name: 'Refresh', exact: true }).click();
    await own.getByRole('tab', { name: 'Details', exact: true }).click();
    const returnNotice = own.getByRole('alert').filter({ hasText: 'Completion returned' });
    await expect(returnNotice).toBeVisible();
    await expect(returnNotice).toContainText(
      'Theory is demonstrated. Add practical test evidence.',
    );
    const revisionPage = await employee.newPage();
    await revisionPage.setViewportSize({ width: 390, height: 844 });
    await revisionPage.goto(inboxUrl);
    const revisionCard = revisionPage.getByRole('button', {
      name: /Revise returned claim Practice safe rollback/,
    });
    await expectScreen(revisionPage, inboxUrl, revisionCard);
    await revisionCard.click();
    const revision = revisionPage.getByRole('region', { name: 'Task workspace', exact: true });
    const revisionForm = revision.getByRole('region', { name: 'Completion draft', exact: true });
    await expectScreen(revisionPage, inboxUrl, revisionForm);
    await expect(revision.getByRole('alert')).toContainText(
      'Theory is demonstrated. Add practical test evidence.',
    );
    await expect(revisionCard).toBeHidden();
    await expectNoHorizontalOverflow(revisionPage);
    await revisionPage.screenshot({
      path: info.outputPath('employee-inbox-revision-mobile.png'),
      fullPage: true,
    });
    await revision.getByRole('button', { name: 'Back to inbox', exact: true }).click();
    await expect(revisionCard).toBeVisible();
    await revisionCard.click();
    await expectScreen(revisionPage, inboxUrl, revisionForm);
    await revision
      .getByRole('textbox', { name: 'Completion description', exact: true })
      .fill('I explained rollback and supplied a successful practical run.');
    await revision
      .getByRole('checkbox', { name: '2026-11-02 · Tested rollback', exact: true })
      .check();
    await expect(revision.getByRole('button', { name: 'Resubmit', exact: true })).toBeEnabled();
    await revision.getByRole('button', { name: 'Resubmit', exact: true }).click();
    await expect(revisionPage.getByText('Completion submitted', { exact: true })).toBeVisible();
    await expectEmptyInbox(revisionPage);

    await own.getByRole('tab', { name: 'Assessment', exact: true }).click();
    await own.getByRole('button', { name: 'Refresh', exact: true }).click();
    await expect(own.getByText('Completion submitted', { exact: true })).toBeVisible();
    await reviewerPage.reload();
    await claimCard.click();
    await expectScreen(reviewerPage, inboxUrl, decisionExplanation);
    await assessmentTask
      .getByRole('textbox', { name: 'Assessment explanation', exact: true })
      .fill('Both activities are completed. Retain the earlier theory finding.');
    await expect(
      assessmentTask.getByRole('checkbox', {
        name: 'The explanation covers preparation and verification. · Review specialist',
        exact: true,
      }),
    ).toBeChecked();
    await recordFinding(
      assessmentTask,
      'Safe rollback · Basic · Demonstrate rollback',
      'The test output demonstrates rollback and subsequent health verification.',
      ['Test output'],
    );
    let draftBlocked = false;
    const heldDraft = new Promise<void>((resolve) => {
      unblockDraft = resolve;
    });
    await employeePage.route('**/review/claim-draft', async (route) => {
      draftBlocked = true;
      await heldDraft;
      await route.continue();
    });
    const unsubmitted =
      'Additional unsubmitted notes must survive acceptance of the earlier submission.';
    await own
      .getByRole('textbox', { name: 'Completion description', exact: true })
      .fill(unsubmitted);
    await expect.poll(() => draftBlocked).toBe(true);
    await reviewerPage.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(reviewerPage);
    await reviewerPage.screenshot({
      path: info.outputPath('objective-review-mobile.png'),
      fullPage: true,
    });
    await assessmentTask.getByRole('button', { name: 'Accept', exact: true }).click();
    await expect(reviewerPage.getByText('Completion accepted', { exact: true })).toBeVisible();
    await expectEmptyInbox(reviewerPage);
    await reviewerPage.goto(assignedReviewUrl);
    const review = reviewerPage.getByRole('main');
    const assignedAssessment = review.getByRole('tab', { name: 'Assessment', exact: true });
    await expectScreen(reviewerPage, assignedReviewUrl, assignedAssessment);
    await assignedAssessment.click();
    await expect(review.getByRole('button', { name: 'Refresh', exact: true })).toBeVisible();
    await own.getByRole('button', { name: 'Refresh', exact: true }).click();
    await expect(own.getByText('Completion accepted', { exact: true }).first()).toBeVisible();
    await expect(own.getByText('Accepted', { exact: true })).toBeVisible();
    await expect(
      own.getByRole('textbox', { name: 'Completion description', exact: true }),
    ).toHaveValue(unsubmitted);
    await expect(
      own.getByRole('textbox', { name: 'Completion description', exact: true }),
    ).toBeDisabled();
    const rejectedDraft = employeePage.waitForResponse(
      (response) =>
        response.url().endsWith('/review/claim-draft') && response.request().method() === 'PUT',
    );
    unblockDraft();
    expect((await rejectedDraft).status()).toBe(409);
    await expect(
      own.getByRole('textbox', { name: 'Completion description', exact: true }),
    ).toHaveValue(unsubmitted);
    await own
      .getByRole('region', { name: 'Completion draft', exact: true })
      .getByRole('button', { name: 'Reload', exact: true })
      .click();
    await expect(own.getByRole('region', { name: 'Completion draft', exact: true })).toHaveCount(0);
    await expect(own.getByRole('button', { name: 'Submit', exact: true })).toHaveCount(0);
    await employeePage.screenshot({
      path: info.outputPath('objective-accepted-desktop.png'),
      fullPage: true,
    });
    const saved = await body<Schema['ObjectiveReviewDetail']>(
      await employee.request.get(`${api}/growth/me/roadmap/objectives/${objective.slug}/review`),
    );
    expect(saved.submissions).toHaveLength(2);
    expect(saved.decisions).toHaveLength(2);
    expect(saved.claimDraft.description).toBe(saved.submissions[1].description);
    expect(saved.decisions[1].retainedFindingIds).toEqual([saved.decisions[0].findings[0].id]);
    expect(saved.decisions[0].findings[0].content.evidenceKeys).toEqual([
      'theory:0',
      'claim',
      'theory:notes',
    ]);
    const plan = await body<Schema['MyRoadmapWorkspace']>(
      await employee.request.get(`${api}/growth/me/roadmap`),
    );
    expect(plan.roadmap!.content.baselines).toHaveLength(0);
    await body(
      await owner.request.put(
        `${api}/growth/mentoring/${subject.slug}/roadmaps/${createdPlan.id}/assessors`,
        {
          headers: ownerHeaders,
          data: {
            userId: ready.sessions.reader.userId,
            isAssigned: false,
            expectedVersion: saved.assignmentVersion,
          },
        },
      ),
    );
    await review.getByRole('button', { name: 'Refresh', exact: true }).click();
    await expect(
      reviewerPage
        .getByRole('alert')
        .filter({ hasText: 'You do not have access to these reviews.' }),
    ).toBeVisible();
    await expect(
      reviewerPage.getByRole('textbox', { name: 'Assessment explanation', exact: true }),
    ).toHaveCount(0);
    await expect(
      reviewerPage.getByRole('link', { name: objective.content.title, exact: true }),
    ).toHaveCount(0);
  } finally {
    unblockDraft();
    for (const context of contexts) await context.close();
    await rm(directory, { recursive: true, force: true });
  }
});
