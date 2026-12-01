import { execFile } from 'node:child_process';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import { promisify } from 'node:util';
import type { components } from '../../../packages/api-client/src/generated/api';
import {
  browserFixtureDirectory,
  employeeOrigin,
  mailOrigin,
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
  type Page,
} from '../fixtures';
import { expectNoHorizontalOverflow } from '../layout';
import { readMail } from '../mail';
import { expectScreen, openPopup } from '../readiness';
import { register } from '../identity';
import { fundOrganization } from '../workforce';
import {
  holdForRecording,
  markRecordedClicks,
  recordHiringToEmployment,
} from '../hiring/record-hiring-workflow';
import {
  copyPublishedAssessment,
  prepareMockAssessmentRecord,
} from '../hiring/mock-assessment-ats';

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

const throughHiring = process.env.UMBRINE_E2E_HIRE_THROUGH_PROBATION === '1';
test('Probation uses a Growth assessment and keeps the Personnel decision separate @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(throughHiring ? 480_000 : 240_000);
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
    for (const context of contexts) await markRecordedClicks(context);
    const auth = await headers(hr);
    const root = `/organizations/${ready.organizationSlug}`;
    const noticesUrl = employeeOrigin + root + '/notifications';
    const hrNotices = await hr.newPage();
    const employeeNotices = await employee.newPage();

    async function openNotices(page: Page) {
      await page.goto(noticesUrl);
      const list = page.getByRole('region', { name: 'Notification list', exact: true });
      await expectScreen(page, noticesUrl, list);
      return list;
    }

    async function expectProbationNotice(page: Page, title: string, caseUrl: string) {
      const list = await openNotices(page);
      const card = list.getByRole('listitem').filter({ hasText: title });
      const link = card.getByRole('link', { name: 'Open probation case', exact: true });
      await expect(link).toHaveAttribute('href', caseUrl);
      return { card, link };
    }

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

    let handoffUrl: string | undefined;
    let casePreparationContext = hr;
    if (throughHiring) {
      const viewport = { width: 1440, height: 1000 };
      const recruiter = await newAppContext(browser, {
        storageState: ready.sessions.owner.path,
        viewport,
        recordVideo:
          process.env.UMBRINE_E2E_RECORD_VIDEO === '1'
            ? { dir: test.info().outputPath('video', 'recruiter'), size: viewport }
            : undefined,
      });
      const assessor = await newAppContext(browser, {
        storageState: ready.sessions.reader.path,
        viewport,
        recordVideo:
          process.env.UMBRINE_E2E_RECORD_VIDEO === '1'
            ? { dir: test.info().outputPath('video', 'interviewer'), size: viewport }
            : undefined,
      });
      const approver = await newAppContext(browser, {
        storageState: ready.sessions.outsider.path,
        viewport,
        recordVideo:
          process.env.UMBRINE_E2E_RECORD_VIDEO === '1'
            ? { dir: test.info().outputPath('video', 'approver'), size: viewport }
            : undefined,
      });
      const hrPartner = await newAppContext(browser, {
        viewport,
        recordVideo:
          process.env.UMBRINE_E2E_RECORD_VIDEO === '1'
            ? { dir: test.info().outputPath('video', 'hr-partner'), size: viewport }
            : undefined,
      });
      contexts.push(recruiter, assessor, approver, hrPartner);
      const hrLogin = await hrPartner.newPage();
      const hrUsername = `handoff-hr-${Date.now()}`;
      await hrLogin.goto(hiringOrigin);
      await register(hrLogin, hrUsername);
      await expect
        .poll(async () => (await hrPartner.request.get(hiringOrigin + '/api/session')).ok())
        .toBe(true);
      const hrSession = await body<{ user: { id: string }; csrfToken: string }>(
        await hrPartner.request.get(hiringOrigin + '/api/session'),
      );
      const hrInvitation = await body<{ token: string }>(
        await hr.request.post(api + '/invitations', {
          headers: auth,
          data: { email: hrUsername + '@example.test' },
        }),
      );
      await body(
        await hrPartner.request.post(
          hiringOrigin + '/api/invitations/' + encodeURIComponent(hrInvitation.token) + '/accept',
          { headers: { 'X-CSRF-TOKEN': hrSession.csrfToken } },
        ),
      );
      for (const permission of [
        'personnel.people.manage',
        'personnel.people.view',
        'personnel.onboarding.manage',
        'personnel.onboarding.maintain-presets',
        'personnel.probation.prepare',
      ])
        await body(
          await hr.request.put(api + '/business-grants/' + hrSession.user.id, {
            headers: auth,
            data: { permission, isGranted: true, expectedVersion: 0 },
          }),
        );
      await hrLogin.close();
      await markRecordedClicks(approver);
      await markRecordedClicks(recruiter);
      await markRecordedClicks(assessor);
      const mockAts = await recruiter.newPage();
      await prepareMockAssessmentRecord(mockAts, 'APP-42');
      handoffUrl = await recordHiringToEmployment({
        recruiter,
        assessor,
        approver,
        personnel: hrPartner,
        organizationSlug: ready.organizationSlug,
        personSlug: person.slug,
        assessorId: mentorId,
        approverId: ready.sessions.outsider.userId,
        onTechnicalAssessmentPublished: (page, summary) =>
          copyPublishedAssessment(page, mockAts, employeeName, summary),
      });
      await expect(mockAts.getByRole('listitem')).toHaveCount(2);
      await expect(mockAts.getByRole('listitem').first()).toContainText(
        'Technical and PM: confirmed',
      );
      await expect(mockAts.getByRole('listitem').last()).toContainText('PM assessment: explained');
      await mockAts.close();
      const personPath = `${api}/personnel/people/${person.slug}`;
      const recorded = await body<Schema['PersonDetail']>(await hr.request.get(personPath));
      await body(
        await hr.request.put(`${personPath}/responsible-hr`, {
          headers: auth,
          data: { userId: hrSession.user.id, isAssigned: true, expectedVersion: recorded.version },
        }),
      );
      await completeOnboarding(
        hrPartner,
        employee,
        ready.sessions.maintainer.userId,
        root,
        person.slug,
      );
      casePreparationContext = hrPartner;
    }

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
    await choose(hrPanel, 'Assessment scope', 'Full published job profile');
    await choose(hrPanel, 'Published job profile', 'Probation engineer · v1', 'Probation engineer');
    await hrPanel.getByRole('button', { name: 'Save', exact: true }).click();
    await expect(hrPanel).toBeHidden();
    const preparationPage =
      casePreparationContext === hr ? hrPage : await casePreparationContext.newPage();
    const preparationPanel = preparationPage.getByRole('dialog');
    if (handoffUrl) {
      const unavailableHandoff = new URL(handoffUrl);
      unavailableHandoff.searchParams.set('period', '00000000-0000-0000-0000-000000000000');
      await preparationPage.goto(unavailableHandoff.toString());
      await expect(preparationPanel.getByLabel('Start date', { exact: true })).toHaveValue('');
      await expect(preparationPanel.getByRole('button', { name: 'Apply preset' })).toBeDisabled();
      await preparationPanel.getByRole('button', { name: 'Return to employee selection' }).click();
      await expect(preparationPanel.getByRole('combobox', { name: 'Employee' })).toBeEnabled();

      const staleHandoff = new URL(handoffUrl);
      staleHandoff.searchParams.set('start', '2026-08-31');
      await preparationPage.goto(staleHandoff.toString());
      await expect(preparationPanel).toBeVisible();
      await expect(preparationPanel.getByLabel('Start date', { exact: true })).toHaveValue(
        '2026-09-01',
      );
      await expect(preparationPanel.getByLabel('Start date', { exact: true })).toBeDisabled();
      await holdForRecording();
    }
    await preparationPage.goto(personnelOrigin + root + '/probation');
    await preparationPage.getByRole('button', { name: 'Start probation', exact: true }).click();
    await choose(preparationPanel, 'Employee', employeeName);
    await choose(preparationPanel, 'Preset', 'Engineering probation');
    await choose(preparationPanel, 'Mentor', 'Browser Reader');
    const startDate = preparationPanel.getByLabel('Start date', { exact: true });
    if (handoffUrl) {
      await expect(startDate).toHaveValue('2026-09-01');
      await expect(startDate).toBeDisabled();
      await expect(startDate).toHaveAccessibleDescription(
        'Uses the first day of the employee’s open employment period.',
      );
    } else {
      await startDate.fill('2026-09-01');
    }
    await preparationPanel.getByRole('button', { name: 'Apply preset', exact: true }).click();
    await expect(preparationPage.getByText('2026-11-30', { exact: true }).first()).toBeVisible();
    const caseUrl = preparationPage.url();
    if (preparationPage !== hrPage) {
      await preparationPage.close();
      await hrPage.goto(caseUrl);
    }
    const id = new URL(caseUrl).pathname.split('/').at(-1)!;
    const caseApi = `${probationApi}/cases/${id}`;
    const reminder = await expectProbationNotice(hrNotices, 'Probation follow-up due', caseUrl);
    await expect(reminder.card.getByText(/Target end date/)).toBeVisible();
    const reminderMail = await readMail(
      hrNotices,
      'review-owner@example.test',
      /^Probation follow-up due$/,
    );
    expect(reminderMail.Text).toContain(caseUrl);
    await hrNotices.screenshot({
      path: info.outputPath('probation-hr-follow-up.png'),
      animations: 'disabled',
    });
    await reminder.link.click();
    await expectScreen(
      hrNotices,
      caseUrl,
      hrNotices.getByRole('button', { name: 'Edit case setup', exact: true }),
    );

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
      if (throughHiring) {
        const assessorPage = await actor.newPage();
        const role = actor === employee ? '06-employee-self-assessment' : '07-mentor-assessment';
        try {
          const url = growthOrigin + root + '/performance-reviews/' + reviewId;
          await assessorPage.goto(url);
          await expectScreen(
            assessorPage,
            url,
            assessorPage.getByRole('heading', {
              name: `Probation assessment · ${employeeName}`,
              exact: true,
            }),
          );
          await assessorPage.getByRole('tab', { name: 'Assessments', exact: true }).click();
          await expect(
            assessorPage.getByRole('textbox', { name: 'Overall conclusion', exact: true }),
          ).toHaveValue(text);
          await holdForRecording();
          const submit = assessorPage.getByRole('button', {
            name: 'Submit assessment',
            exact: true,
          });
          await expect(submit).toBeEnabled();
          await submit.click();
          await expect
            .poll(
              async () =>
                (await getReview(actor)).participants.find(({ id }) => id === participant.id)
                  ?.submitted,
            )
            .toBe(true);
          await holdForRecording();
        } finally {
          const video = assessorPage.video();
          await assessorPage.close();
          if (video) {
            await video.saveAs(test.info().outputPath('walkthrough', role + '.webm'));
            await video.delete();
          }
        }
      } else {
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

    const decision = await expectProbationNotice(hrNotices, 'Probation decision ready', caseUrl);
    await expect(hrNotices.getByText('Probation follow-up due', { exact: true })).toHaveCount(0);
    const decisionMail = await readMail(
      hrNotices,
      'review-owner@example.test',
      /^Probation decision ready$/,
    );
    expect(decisionMail.Text).toContain(caseUrl);
    expect(decisionMail.Text).not.toContain(privateNotes);
    expect(decisionMail.Text).not.toContain(mentorFeedback);
    await hrNotices.screenshot({
      path: info.outputPath('probation-hr-decision-ready.png'),
      animations: 'disabled',
    });
    await decision.link.click();
    await expectScreen(
      hrNotices,
      caseUrl,
      hrNotices.getByRole('button', { name: 'Record probation outcome', exact: true }),
    );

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
    const extension = await expectProbationNotice(employeeNotices, 'Probation extended', caseUrl);
    await expect(extension.card.getByText(/Target end date/)).toBeVisible();
    const extensionMail = await readMail(
      employeeNotices,
      'review-maintainer@example.test',
      /^Probation extended$/,
    );
    expect(extensionMail.Text).toContain(caseUrl);
    expect(extensionMail.Text).not.toContain('Allow additional mentored practice.');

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

    const outcome = await expectProbationNotice(
      employeeNotices,
      'Probation decision recorded',
      caseUrl,
    );
    await expectNoHorizontalOverflow(employeeNotices);
    await employeeNotices.screenshot({
      path: info.outputPath('probation-employee-decision-mobile.png'),
      animations: 'disabled',
    });
    const outcomeMail = await readMail(
      employeeNotices,
      'review-maintainer@example.test',
      /^Probation decision recorded$/,
    );
    expect(outcomeMail.Text).toContain(caseUrl);
    expect(outcomeMail.Text).not.toContain('Successful probation based on the mentor assessment.');

    await outcome.card.getByRole('button', { name: 'Mark as read', exact: true }).click();
    await expect(outcome.card.getByText('Read', { exact: true })).toBeVisible();
    await outcome.link.click();
    await expectScreen(
      employeeNotices,
      caseUrl,
      employeeNotices.getByRole('heading', { name: 'My probation', exact: true }),
    );
    await expect(employeeNotices.getByText(privateNotes, { exact: false })).toHaveCount(0);
    await expect(
      (await openNotices(hrNotices)).getByText('Probation decision ready', { exact: true }),
    ).toHaveCount(0);

    const mailbox = await employee.newPage();
    await mailbox.goto(mailOrigin);
    await mailbox.getByText('Probation decision recorded', { exact: true }).click();
    await expect(
      mailbox.getByText('Open the probation case in Umbrine:', { exact: false }).first(),
    ).toBeVisible();
    await mailbox.screenshot({
      path: info.outputPath('probation-employee-email.png'),
      animations: 'disabled',
    });
    await mailbox.close();

    const [preset] = await body<Schema['ProbationPreset'][]>(
      await hr.request.get(probationApi + '/presets'),
    );
    let cancellationPersonSlug = person.slug;
    if (throughHiring) {
      // The handoff employee already used their employment period. Use a separate
      // recorded person for the destructive branch of the walkthrough.
      const currentPeople = await body<Schema['PersonSummary'][]>(
        await hr.request.get(api + '/personnel/people'),
      );
      const alternatePerson = currentPeople.find(
        ({ displayName }) => displayName === 'PM interviewer',
      )!;
      await body(
        await hr.request.put(`${api}/personnel/people/${alternatePerson.slug}/responsible-hr`, {
          headers: auth,
          data: {
            userId: ready.sessions.owner.userId,
            isAssigned: true,
            expectedVersion: alternatePerson.version,
          },
        }),
      );
      cancellationPersonSlug = alternatePerson.slug;
    }

    const alternative = await body<Schema['ProbationCaseDetail']>(
      await hr.request.post(probationApi + '/cases', {
        headers: auth,
        data: {
          personSlug: cancellationPersonSlug,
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
    if (!throughHiring) {
      const cancelledUrl = personnelOrigin + root + '/probation/' + alternative.case.id;
      const cancellation = await expectProbationNotice(
        employeeNotices,
        'Probation cancelled',
        cancelledUrl,
      );
      const cancellationMail = await readMail(
        employeeNotices,
        'review-maintainer@example.test',
        /^Probation cancelled$/,
      );
      expect(cancellationMail.Text).toContain(cancelledUrl);
      expect(cancellationMail.Text).not.toContain('Employee withdrew.');
      await cancellation.link.click();
      await expectScreen(
        employeeNotices,
        cancelledUrl,
        employeeNotices.getByText('Employee withdrew.', { exact: true }),
      );
    }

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

async function completeOnboarding(
  hr: BrowserContext,
  employee: BrowserContext,
  employeeUserId: string,
  root: string,
  personSlug: string,
) {
  const api = personnelOrigin + '/api' + root + '/personnel';
  const casePath = `${api}/people/${personSlug}/onboarding`;
  const auth = await headers(hr);
  const title = 'Acknowledge first-day briefing';
  const preset = await body<Schema['ChecklistPreset']>(
    await hr.request.post(`${api}/onboarding/presets`, {
      headers: auth,
      data: {
        name: 'Hiring handoff starter',
        activities: [{ title, kind: 'External', workingDayOffset: 0 }],
        expectedVersion: 0,
      },
    }),
  );
  const workspace = await body<Schema['ChecklistWorkspace']>(await hr.request.get(casePath));
  expect(workspace.employment?.startOn).toBe('2026-09-01');
  const draft = await body<Schema['ChecklistWorkspace']>(
    await hr.request.post(casePath, {
      headers: auth,
      data: {
        employmentPeriodId: workspace.employment!.id,
        presetId: preset.id,
        presetVersion: preset.version,
      },
    }),
  );
  const assigned = await body<Schema['ChecklistWorkspace']>(
    await hr.request.put(casePath, {
      headers: auth,
      data: {
        expectedVersion: draft.case!.version,
        activities: draft.case!.activities.map(({ id, title, kind, dueOn }) => ({
          id,
          title,
          kind,
          dueOn,
          assigneeId: employeeUserId,
        })),
      },
    }),
  );
  await body(
    await hr.request.post(casePath + '/start', {
      headers: auth,
      data: { expectedVersion: assigned.case!.version },
    }),
  );

  const inbox = await employee.newPage();
  try {
    await inbox.goto(employeeOrigin + root + '/inbox');
    await inbox.getByRole('button', { name: new RegExp(title) }).click();
    await inbox
      .getByRole('button', { name: 'Confirm external work complete', exact: true })
      .click();
    await expect(
      inbox.getByRole('status').filter({ hasText: 'Onboarding activity completed.' }),
    ).toBeVisible();
  } finally {
    await inbox.close();
  }

  const observed = await body<Schema['ChecklistWorkspace']>(await hr.request.get(casePath));
  const closed = await body<Schema['ChecklistWorkspace']>(
    await hr.request.post(casePath + '/close', {
      headers: auth,
      data: { expectedVersion: observed.case!.version },
    }),
  );
  expect(closed.case?.state).toBe('Closed');
}
