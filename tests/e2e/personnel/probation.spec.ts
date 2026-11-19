import { execFile } from 'node:child_process';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import { promisify } from 'node:util';
import type { components } from '../../../packages/api-client/src/generated/api';
import {
  browserFixtureDirectory,
  growthOrigin,
  hiringOrigin,
  organizationOrigin,
  personnelOrigin,
} from '../environment';
import {
  expect,
  newAppContext,
  test,
  type APIResponse,
  type BrowserContext,
  type Locator,
} from '../fixtures';
import { expectNoHorizontalOverflow } from '../layout';
import { expectScreen, openPopup } from '../readiness';
import { fundOrganization } from '../workforce';

type Schema = components['schemas'];
const execute = promisify(execFile);

async function body<T>(response: Pick<APIResponse, 'ok' | 'text' | 'json'>): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

async function headers(context: BrowserContext) {
  const session = await body<{ csrfToken: string }>(
    await context.request.get(personnelOrigin + '/api/session'),
  );
  return { 'X-CSRF-TOKEN': session.csrfToken };
}

async function choose(panel: Locator, label: string, value: string, search = value) {
  await panel.getByRole('combobox', { name: label, exact: true }).fill(search);
  await panel.page().getByRole('option', { name: value, exact: true }).click();
}

test('Probation uses a Growth assessment and keeps the Personnel decision separate @smoke', async ({
  browser,
}) => {
  test.setTimeout(240_000);
  const directory = browserFixtureDirectory('probation');
  const contexts: BrowserContext[] = [];
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'personnel',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Probation ${Date.now()}`,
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
    for (const actor of ['owner', 'maintainer', 'reader']) {
      const viewport =
        actor === 'maintainer' ? { width: 390, height: 844 } : { width: 1440, height: 1000 };
      const recordVideo =
        process.env.UMBRINE_E2E_RECORD_VIDEO === '1'
          ? { dir: test.info().outputPath('video', actor), size: viewport }
          : undefined;
      contexts.push(
        await newAppContext(browser, {
          storageState: ready.sessions[actor].path,
          viewport,
          recordVideo,
        }),
      );
    }

    const [hr, employee, mentor] = contexts;
    const auth = await headers(hr);
    const root = `/organizations/${ready.organizationSlug}`;
    const api = personnelOrigin + '/api' + root;
    const probationApi = api + '/personnel/probation';
    const employeeName = 'Review Alex Mentor';
    const people = await body<Schema['PersonSummary'][]>(
      await hr.request.get(api + '/personnel/people'),
    );
    const person = people.find(({ displayName }) => displayName === employeeName)!;
    const { userId: mentorId } = ready.sessions.reader;
    await body(
      await hr.request.put(api + '/business-grants/' + mentorId, {
        headers: auth,
        data: { permission: 'growth.review.contribute', isGranted: true, expectedVersion: 0 },
      }),
    );

    let skill = await body<Schema['SkillDetail']>(
      await hr.request.post(api + '/growth/skills', { headers: auth }),
    );
    skill = await body<Schema['SkillDetail']>(
      await hr.request.put(`${api}/growth/skills/${skill.slug}/draft`, {
        headers: auth,
        data: {
          expectedVersion: skill.version,
          content: {
            name: 'Rollback ability',
            description: 'Safely restore a working deployment.',
            sourceText: '',
            levels: [
              {
                key: 'basic',
                label: 'Basic',
                description: '',
                includesLowerLevels: true,
                lowerLevelExceptions: '',
                points: [
                  { key: 'practice', description: 'Demonstrate rollback.', requiredXp: null },
                ],
              },
            ],
          },
        } satisfies Schema['SaveSkillDraft'],
      }),
    );
    await body(
      await hr.request.post(`${api}/growth/skills/${skill.slug}/publish`, {
        headers: auth,
        data: { expectedVersion: skill.version },
      }),
    );
    const draftProfile = await body<Schema['TargetProfileDetail']>(
      await hr.request.post(api + '/growth/target-profiles', { headers: auth }),
    );
    const profile = await body<Schema['TargetProfileDetail']>(
      await hr.request.put(`${api}/growth/target-profiles/${draftProfile.slug}/draft`, {
        headers: auth,
        data: {
          expectedVersion: draftProfile.version,
          content: {
            name: 'Probation engineer',
            description: 'Rollback practice.',
            sourceText: '',
            requirements: [{ skillSlug: skill.slug, revision: 1, levelKey: 'basic' }],
          },
        },
      }),
    );
    await body(
      await hr.request.post(`${api}/growth/target-profiles/${profile.slug}/publish`, {
        headers: auth,
        data: { expectedVersion: profile.version },
      }),
    );

    const hrPage = await hr.newPage();
    await hrPage.goto(personnelOrigin + root + '/people');
    const hrNavigation = hrPage.getByRole('dialog', { name: 'Personnel', exact: true });
    await openPopup(
      hrPage.getByRole('button', { name: 'Open navigation', includeHidden: true }),
      hrNavigation,
    );
    await hrNavigation.getByRole('link', { name: 'Probation' }).click();
    await hrPage.getByRole('link', { name: 'Probation presets', exact: true }).click();
    await hrPage.getByRole('button', { name: 'New preset', exact: true }).click();
    const hrPanel = hrPage.getByRole('dialog');
    await hrPanel
      .getByRole('textbox', { name: 'Preset name', exact: true })
      .fill('Engineering probation');
    await hrPanel.getByRole('spinbutton', { name: 'Duration in days', exact: true }).fill('91');
    await hrPanel
      .getByRole('textbox', { name: 'Shared expectations', exact: true })
      .fill('Practice rollback with a mentor.');
    await hrPanel.getByRole('button', { name: 'Add check-in', exact: true }).click();
    await hrPanel
      .getByRole('textbox', { name: 'Check-in name', exact: true })
      .fill('First-month check-in');
    await hrPanel.getByRole('spinbutton', { name: 'Day of probation', exact: true }).fill('30');
    await choose(hrPanel, 'Assessment scope', 'Full published role profile');
    await choose(
      hrPanel,
      'Published role profile',
      'Probation engineer · v1',
      'Probation engineer',
    );
    await hrPanel.getByRole('button', { name: 'Save', exact: true }).click();
    await expect(hrPanel).toBeHidden();
    await hrPage.getByRole('link', { name: 'All probation cases', exact: true }).click();
    await hrPage.getByRole('button', { name: 'Start probation', exact: true }).click();
    await choose(hrPanel, 'Employee', employeeName);
    await choose(hrPanel, 'Preset', 'Engineering probation');
    await choose(hrPanel, 'Mentor', 'Browser Reader');
    await hrPanel.getByLabel('Start date', { exact: true }).fill('2026-09-01');
    await hrPanel.getByRole('button', { name: 'Apply preset', exact: true }).click();
    await expect(hrPage.getByText('2026-11-30', { exact: true }).first()).toBeVisible();
    const caseUrl = hrPage.url();
    const id = new URL(caseUrl).pathname.split('/').at(-1)!;
    const caseApi = `${probationApi}/cases/${id}`;
    await hrPage.getByRole('button', { name: 'Edit case setup', exact: true }).click();
    await choose(hrPanel, 'Consolidator', 'Browser Owner');
    await choose(hrPanel, 'Final Growth approver', 'Browser Owner');
    await hrPanel.getByRole('spinbutton', { name: 'Review due date offset in days' }).fill('-2');
    const privateNotes = 'Confidential prep: internal HR context';
    await hrPanel
      .getByRole('textbox', { name: 'Confidential HR notes', exact: true })
      .fill(privateNotes);
    await hrPanel.getByRole('button', { name: 'Save', exact: true }).click();
    await expect(hrPanel).toBeHidden();
    await expect(hrPage.getByText('2026-11-28', { exact: true })).toBeVisible();

    const employeePage = await employee.newPage();
    await employeePage.goto(personnelOrigin + root + '/people');
    const employeeNavigation = employeePage.getByRole('dialog', { name: 'Personnel', exact: true });
    await openPopup(
      employeePage.getByRole('button', { name: 'Open navigation', includeHidden: true }),
      employeeNavigation,
    );
    await employeeNavigation.getByRole('link', { name: 'Probation' }).click();
    await employeePage.getByRole('link', { name: employeeName, exact: true }).click();
    await expect(
      employeePage.getByRole('heading', { name: 'My probation', exact: true }),
    ).toBeVisible();
    await expect(employeePage.getByText('First-month check-in', { exact: true })).toBeVisible();
    await expect(employeePage.getByText(privateNotes)).toHaveCount(0);
    await employeePage
      .getByRole('button', { name: 'Add comment or evidence', exact: true })
      .click();
    const employeePanel = employeePage.getByRole('dialog');
    await employeePanel
      .getByRole('textbox', { name: 'Comment', exact: true })
      .fill('Practiced a rollback with Morgan.');
    await employeePanel
      .getByRole('textbox', { name: 'Evidence link (optional)', exact: true })
      .fill('https://example.test/rollback');
    await employeePanel.getByRole('button', { name: 'Post contribution', exact: true }).click();
    await expect(
      employeePage.getByRole('link', { name: 'Open evidence link', exact: true }),
    ).toBeVisible();
    await expectNoHorizontalOverflow(employeePage);
    expect((await mentor.request.get(caseApi)).status()).toBe(404);

    await hrPage.reload();
    const preparation = hrPage.waitForResponse(
      (response) =>
        response.url() === caseApi + '/review' && response.request().method() === 'POST',
    );
    await hrPage.getByRole('button', { name: 'Prepare Growth review', exact: true }).click();
    const { reviewId } = await body<Schema['ProbationCaseDetail']>(await preparation);
    expect(reviewId).toBeTruthy();
    await hrPage.getByRole('link', { name: 'Open Growth review', exact: true }).click();
    await expectScreen(
      hrPage,
      growthOrigin + root + '/performance-reviews/' + reviewId,
      hrPage.getByRole('heading', { name: `Probation assessment · ${employeeName}`, exact: true }),
    );
    const reviewApi = api + '/growth/performance-reviews/' + reviewId;
    const getReview = async (actor: BrowserContext) =>
      body<Schema['PerformanceReviewDetail']>(await actor.request.get(reviewApi));
    let review = await getReview(hr);
    expect(review.state).toBe('Draft');
    expect(review.preparation.dueOn).toBe('2026-11-28');
    expect(review.skills.map(({ skillSlug }) => skillSlug)).toEqual([skill.slug]);

    await hrPage.getByRole('tab', { name: 'Setup', exact: true }).click();
    await hrPage.getByRole('button', { name: 'Draft with assistant', exact: true }).click();
    const assistant = hrPage.getByRole('region', { name: 'Drafting assistant', exact: true });
    await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
    const apply = assistant.getByRole('button', { name: 'Apply proposal', exact: true });
    await expect(apply).toBeEnabled();
    await apply.click();
    await expect(apply).toBeHidden();
    expect((await getReview(hr)).state).toBe('Draft');
    await hrPage.getByRole('button', { name: 'Draft with assistant', exact: true }).click();
    await hrPage.getByRole('button', { name: 'Start review', exact: true }).click();
    await expect.poll(async () => (await getReview(hr)).state).toBe('Assessing');

    const finding = (text: string, levelDecision: 'Retain' | 'Confirm' = 'Retain') => ({
      overallConclusion: text,
      skills: [
        {
          skillSlug: skill.slug,
          outcome: 'Demonstrated' as const,
          levelKey: 'basic',
          narrative: text,
          assessedPointKeys: ['practice'],
          deferralReason: '',
          levelDecision,
        },
      ],
    });
    const mentorFeedback = 'Private mentor observation until approval';
    for (const [actor, userId, text] of [
      [employee, ready.sessions.maintainer.userId, 'Employee reflection'],
      [mentor, mentorId, mentorFeedback],
    ] as const) {
      const actorHeaders = await headers(actor);
      review = await getReview(actor);
      const participant = review.participants.find(({ person }) => person.userId === userId)!;
      review = await body<Schema['PerformanceReviewDetail']>(
        await actor.request.put(`${reviewApi}/participants/${participant.id}/draft`, {
          headers: actorHeaders,
          data: { expectedVersion: participant.version, content: finding(text) },
        }),
      );
      await body(
        await actor.request.post(`${reviewApi}/participants/${participant.id}/submit`, {
          headers: actorHeaders,
          data: {
            expectedReviewVersion: review.version,
            expectedVersion: review.participants.find(({ id }) => id === participant.id)!.version,
          },
        }),
      );
    }
    const beforeApproval = await getReview(employee);
    expect(JSON.stringify(beforeApproval)).not.toContain(mentorFeedback);
    expect(beforeApproval.consolidation).toBeNull();

    review = await getReview(hr);
    review = await body<Schema['PerformanceReviewDetail']>(
      await hr.request.put(reviewApi + '/consolidation', {
        headers: auth,
        data: {
          expectedReviewVersion: review.version,
          expectedVersion: review.consolidation!.version,
          content: finding('Observed full rollback ability.', 'Confirm'),
        },
      }),
    );
    await body(
      await hr.request.post(reviewApi + '/consolidation/submit', {
        headers: auth,
        data: {
          expectedReviewVersion: review.version,
          expectedVersion: review.consolidation!.version,
        },
      }),
    );
    await hrPage.reload();
    await hrPage.getByRole('tab', { name: 'Progress', exact: true }).click();
    await hrPage.getByRole('button', { name: 'Approve and close', exact: true }).click();
    await expect.poll(async () => (await getReview(hr)).state).toBe('Closed');
    expect(JSON.stringify(await getReview(employee))).toContain(mentorFeedback);
    const standing = await body<Schema['PersonSkillLevel'][]>(
      await hr.request.get(`${api}/personnel/people/${person.slug}/skill-levels`),
    );
    expect(standing).toEqual([expect.objectContaining({ reviewId, levelKey: 'basic' })]);

    await hrPage.goto(caseUrl);
    await expect(hrPage.getByText('Awaiting Personnel decision', { exact: true })).toBeVisible();
    await hrPage.getByRole('button', { name: 'Extend probation', exact: true }).click();
    await hrPanel.getByLabel('New target end date', { exact: true }).fill('2026-12-31');
    await hrPanel
      .getByRole('textbox', { name: 'Shared reason', exact: true })
      .fill('Allow additional mentored practice.');
    await hrPanel.getByRole('button', { name: 'Extend probation', exact: true }).click();
    await expect(hrPanel).toBeHidden();
    expect((await getReview(hr)).state).toBe('Closed');
    await employeePage.reload();
    await expect(employeePage.getByText('2026-11-30 → 2026-12-31', { exact: true })).toBeVisible();

    await hrPage.getByRole('button', { name: 'Record probation outcome', exact: true }).click();
    await choose(hrPanel, 'Probation outcome', 'Successful');
    await hrPanel
      .getByRole('textbox', { name: 'Shared outcome note', exact: true })
      .fill('Successful probation based on the mentor assessment.');
    await hrPanel.getByRole('button', { name: 'Record probation outcome', exact: true }).click();
    await expect(hrPanel).toBeHidden();
    await employeePage.reload();
    await expect(
      employeePage.getByText('Successful probation based on the mentor assessment.', {
        exact: true,
      }),
    ).toBeVisible();

    const [preset] = await body<Schema['ProbationPreset'][]>(
      await hr.request.get(probationApi + '/presets'),
    );
    const alternative = await body<Schema['ProbationCaseDetail']>(
      await hr.request.post(probationApi + '/cases', {
        headers: auth,
        data: {
          personSlug: person.slug,
          presetId: preset.id,
          expectedPresetVersion: preset.version,
          startOn: '2026-09-01',
          mentorUserId: mentorId,
        },
      }),
    );
    const alternativeApi = `${probationApi}/cases/${alternative.case.id}`;
    const alternateReview = await body<Schema['ProbationCaseDetail']>(
      await hr.request.post(alternativeApi + '/review', {
        headers: auth,
        data: { expectedVersion: alternative.version },
      }),
    );
    expect(alternateReview.reviewId).toBeTruthy();
    await hrPage.goto(personnelOrigin + root + '/probation/' + alternative.case.id);
    await hrPage.getByRole('button', { name: 'Cancel probation', exact: true }).click();
    await hrPanel
      .getByRole('textbox', { name: 'Shared reason', exact: true })
      .fill('Employee withdrew.');
    await hrPanel.getByRole('button', { name: 'Cancel probation', exact: true }).click();
    await expect(hrPage.getByText('Employee withdrew.', { exact: true })).toBeVisible();
    expect(
      (
        await body<Schema['PerformanceReviewDetail']>(
          await hr.request.get(api + '/growth/performance-reviews/' + alternateReview.reviewId),
        )
      ).state,
    ).toBe('Draft');
  } finally {
    await Promise.all(contexts.map((context) => context.close()));
    await rm(directory, { recursive: true, force: true });
  }
});
