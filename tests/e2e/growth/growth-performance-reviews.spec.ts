import { expectSaved } from '../readiness';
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
import { readFile, rm, mkdir } from 'node:fs/promises';
import { fundOrganization } from '../workforce';
import { join } from 'node:path';
import {
  browserFixtureDirectory,
  employeeOrigin,
  growthOrigin,
  organizationOrigin,
  personnelOrigin,
  hiringOrigin,
} from '../environment';
import { expectNoHorizontalOverflow } from '../layout';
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
async function choose(panel: Locator, label: string, value: string) {
  await panel.getByRole('combobox', { name: label, exact: true }).fill(value);
  await panel.page().getByRole('option', { name: value, exact: true }).click();
}

async function applyAssistantWithPendingGuard(page: Page, field: Locator, action: Locator) {
  await page.getByRole('button', { name: 'Draft with assistant', exact: true }).click();
  const assistant = page.getByRole('region', { name: 'Drafting assistant', exact: true });
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  const apply = assistant.getByRole('button', { name: 'Apply proposal', exact: true });
  await expect(apply).toBeEnabled();
  let releaseAdoption = () => {};
  const heldAdoption = new Promise<void>((resolve) => {
    releaseAdoption = resolve;
  });
  let adoptionRequested = false;
  const pattern = '**/assistance/*/adopt';
  await page.route(pattern, async (route) => {
    adoptionRequested = true;
    await heldAdoption;
    await route.continue();
  });
  try {
    await apply.click();
    await expect.poll(() => adoptionRequested).toBe(true);
    await expect(field).toBeDisabled();
    await expect(action).toBeDisabled();
  } finally {
    releaseAdoption();
  }
  await expect(field).toBeEnabled();
  await expect(apply).toBeHidden();
  await page.unroute(pattern);
  await page.getByRole('button', { name: 'Draft with assistant', exact: true }).click();
}

async function actWithPendingGuard(page: Page, pattern: string, action: Locator, field: Locator) {
  let release = () => {};
  const held = new Promise<void>((resolve) => {
    release = resolve;
  });
  let requested = false;
  await page.route(pattern, async (route) => {
    requested = true;
    await held;
    await route.continue();
  });
  try {
    await action.click();
    await expect.poll(() => requested).toBe(true);
    await expect(field).toBeDisabled();
    await expect(action).toBeDisabled();
  } finally {
    release();
  }
  await expect(action).toBeHidden();
  await page.unroute(pattern);
}

test('Formal PPR releases feedback at approval and shows confirmed standing in Personnel @smoke', async ({
  browser,
}) => {
  test.setTimeout(240000);
  const directory = browserFixtureDirectory('performance-review');
  const contexts: BrowserContext[] = [];
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `PPR ${Date.now()}`,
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
    await mkdir('.artifacts/review-coverage', { recursive: true });
    for (const role of ['owner', 'maintainer', 'reader'])
      contexts.push(
        await newAppContext(browser, {
          storageState: ready.sessions[role].path,

          viewport:
            role === 'maintainer' ? { width: 390, height: 844 } : { width: 1440, height: 1000 },
        }),
      );
    const [hr, employee, assessor] = contexts;
    const auth = await headers(hr);
    const root = `/organizations/${ready.organizationSlug}`;
    const api = `${growthOrigin}/api${root}`;
    const people = await body<Schema['PersonSummary'][]>(
      await hr.request.get(api + '/personnel/people'),
    );
    const summary = people.find((p) => p.displayName === 'Review Alex Mentor')!;
    const person = await body<Schema['PersonDetail']>(
      await hr.request.get(`${api}/personnel/people/${summary.slug}`),
    );
    await body(
      await hr.request.put(`${api}/personnel/people/${person.slug}/responsible-hr`, {
        headers: auth,
        data: {
          expectedVersion: person.version,
          userId: ready.sessions.owner.userId,
          isAssigned: true,
        },
      }),
    );
    await body(
      await hr.request.put(`${api}/business-grants/${ready.sessions.reader.userId}`, {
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
            description: '',
            sourceText: '',
            levels: [
              {
                key: 'basic',
                label: 'Basic',
                description: '',
                includesLowerLevels: true,
                lowerLevelExceptions: '',
                points: [
                  { key: 'practice', description: 'Demonstrate recovery.', requiredXp: null },
                ],
              },
            ],
          },
        },
      }),
    );
    await body(
      await hr.request.post(`${api}/growth/skills/${skill.slug}/publish`, {
        headers: auth,
        data: { expectedVersion: skill.version },
      }),
    );
    let second = await body<Schema['SkillDetail']>(
      await hr.request.post(api + '/growth/skills', { headers: auth }),
    );
    second = await body<Schema['SkillDetail']>(
      await hr.request.put(`${api}/growth/skills/${second.slug}/draft`, {
        headers: auth,
        data: {
          expectedVersion: second.version,
          content: { ...skill.draft!.content, name: 'Release planning' },
        },
      }),
    );
    await body(
      await hr.request.post(`${api}/growth/skills/${second.slug}/publish`, {
        headers: auth,
        data: { expectedVersion: second.version },
      }),
    );
    let profile = await body<Schema['TargetProfileDetail']>(
      await hr.request.post(api + '/growth/target-profiles', { headers: auth }),
    );
    profile = await body<Schema['TargetProfileDetail']>(
      await hr.request.put(`${api}/growth/target-profiles/${profile.slug}/draft`, {
        headers: auth,
        data: {
          expectedVersion: profile.version,
          content: {
            name: 'Reliable delivery engineer',
            description: 'Review the complete role profile.',
            sourceText: '',
            requirements: [
              { skillSlug: skill.slug, revision: 1, levelKey: 'basic' },
              { skillSlug: second.slug, revision: 1, levelKey: 'basic' },
            ],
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
    const blank = await body<Schema['PerformanceReviewDetail']>(
      await hr.request.post(api + '/growth/performance-reviews', {
        headers: auth,
        data: { personSlug: person.slug },
      }),
    );
    const blankPage = await hr.newPage();
    await blankPage.goto(growthOrigin + root + '/performance-reviews/' + blank.id);
    await expect(
      blankPage.getByRole('combobox', { name: 'Current role profile', exact: true }),
    ).toBeVisible();
    await expect(
      blankPage.getByRole('combobox', { name: 'Current role profile', exact: true }),
    ).toHaveValue('Choose a published profile');
    await body(
      await hr.request.post(`${api}/growth/performance-reviews/${blank.id}/cancel`, {
        headers: auth,
        data: { expectedVersion: blank.version, reason: 'Empty profile setup verified.' },
      }),
    );
    await blankPage.close();
    const rolePage = await hr.newPage();
    await rolePage.goto(personnelOrigin + root + '/people/' + person.slug);
    await rolePage.getByRole('tab', { name: 'Role profiles', exact: true }).click();
    await rolePage.getByRole('button', { name: 'Assign profile', exact: true }).click();
    const rolePanel = rolePage.getByRole('dialog', { name: 'Assign profile', exact: true });
    await choose(rolePanel, 'Role profile', 'Reliable delivery engineer');
    await rolePanel
      .getByRole('textbox', { name: 'Job title (optional)', exact: true })
      .fill('Software engineer');
    await rolePanel.getByLabel('Effective from', { exact: true }).fill('2026-01-01');
    await rolePanel
      .getByRole('textbox', { name: 'Reason', exact: true })
      .fill('Record current role expectations.');
    await rolePanel.getByRole('button', { name: 'Save', exact: true }).click();
    await expect(rolePanel).toBeHidden();
    await rolePage.close();
    const employeeAuth = await headers(employee);
    const plan = await body<Schema['RoadmapDetail']>(
      await employee.request.post(api + '/growth/me/roadmap', { headers: employeeAuth }),
    );
    let objective = await body<Schema['RoadmapObjectiveDetail']>(
      await employee.request.post(`${api}/growth/me/roadmaps/${plan.id}/objectives`, {
        headers: employeeAuth,
      }),
    );
    objective = await body<Schema['RoadmapObjectiveDetail']>(
      await employee.request.put(`${api}/growth/me/roadmap/objectives/${objective.slug}`, {
        headers: employeeAuth,
        data: {
          expectedVersion: objective.version,
          content: {
            ...objective.content,
            title: 'Practice reliable delivery',
            activities: 'Plan and run a staging exercise.',
            requirements: [
              { skillSlug: skill.slug, revision: 1, levelKey: 'basic', pointKey: 'practice' },
            ],
            progress: [
              {
                key: 'practice-log',
                recordedOn: '2026-11-01',
                notes: 'Recovery practice notes retained for self-assessment.',
                evidence: [],
              },
            ],
          },
        },
      }),
    );
    await body(
      await hr.request.put(api + '/growth/experience-policy', {
        headers: auth,
        data: {
          expectedRevision: 0,
          activeMonthsPerXp: 6,
          description: 'Six active months per XP.',
        },
      }),
    );
    const experience = await body<Schema['ExperienceDetail']>(
      await employee.request.post(api + '/growth/me/experience', { headers: employeeAuth }),
    );
    await body(
      await employee.request.put(`${api}/growth/me/experience/${experience.id}`, {
        headers: employeeAuth,
        data: {
          expectedVersion: experience.version,
          content: {
            title: 'Reliable delivery project',
            context: 'Product delivery and operations',
            startsOn: '2026-01-01',
            endsOn: '2026-06-30',
            frequency: 'Daily hands-on work',
            responsibilities: 'Planned releases and practiced recovery with the team.',
            skills: [skill, second].map((item) => ({
              skillSlug: item.slug,
              skillName: item.draft?.content.name ?? item.published?.content.name ?? '',
              activeMonths: 6,
            })),
            evidence: [
              {
                label: 'Delivery log',
                url: null,
                suppliedText: 'Recorded release planning and observed recovery exercises.',
              },
            ],
          },
        },
      }),
    );
    const experiencePage = await employee.newPage();
    await experiencePage.goto(growthOrigin + root + '/experience/' + experience.id);
    let releaseExperienceSave = () => {};
    const heldExperienceSave = new Promise<void>((resolve) => {
      releaseExperienceSave = resolve;
    });
    let experienceSaveRequested = false;
    await experiencePage.route(`**/growth/me/experience/${experience.id}`, async (route) => {
      if (route.request().method() === 'PUT' && !experienceSaveRequested) {
        experienceSaveRequested = true;
        await heldExperienceSave;
      }
      await route.continue();
    });
    const experienceTitle = experiencePage.getByRole('textbox', { name: 'Title', exact: true });
    const responsibilities = experiencePage.getByRole('textbox', {
      name: 'Your responsibilities and activities',
      exact: true,
    });
    const newerResponsibilities = 'Newer human edits made while the title save is pending.';
    try {
      await experienceTitle.fill('  Reliable delivery project  ');
      await expect.poll(() => experienceSaveRequested).toBe(true);
      await responsibilities.fill(newerResponsibilities);
    } finally {
      releaseExperienceSave();
    }
    await expect(experienceTitle).toHaveValue('Reliable delivery project');
    await expect(responsibilities).toHaveValue(newerResponsibilities);
    await expectSaved(experiencePage);
    const savedExperience = await body<Schema['ExperienceDetail']>(
      await employee.request.get(`${api}/growth/me/experience/${experience.id}`),
    );
    expect(savedExperience.content.responsibilities).toBe(newerResponsibilities);
    await experiencePage.close();
    let review = await body<Schema['PerformanceReviewDetail']>(
      await hr.request.post(api + '/growth/performance-reviews', {
        headers: auth,
        data: { personSlug: person.slug },
      }),
    );
    const path = `${api}/growth/performance-reviews/${review.id}`;
    review = await body<Schema['PerformanceReviewDetail']>(
      await hr.request.put(path + '/preparation', {
        headers: auth,
        data: {
          expectedVersion: review.version,
          content: {
            ...review.preparation,
            title: 'Current proficiency review',
            consolidatorUserId: ready.sessions.owner.userId,
            approverUserId: ready.sessions.owner.userId,
            stages: [
              {
                key: 'self',
                name: 'Self-assessment',
                participants: [{ userId: ready.sessions.maintainer.userId, required: true }],
              },
              {
                key: 'assessment',
                name: 'Independent assessment',
                participants: [{ userId: ready.sessions.reader.userId, required: true }],
              },
            ],
            skills: [],
          },
        },
      }),
    );
    const url = growthOrigin + root + '/performance-reviews/' + review.id;
    const hrPage = await hr.newPage();
    await hrPage.goto(url);
    await hrPage.getByRole('tab', { name: 'Setup', exact: true }).click();
    await expect(
      hrPage.getByRole('combobox', { name: 'Current role profile', exact: true }),
    ).toHaveValue('Reliable delivery engineer');
    await hrPage.getByRole('button', { name: 'Use full profile', exact: true }).click();
    const scopePanel = hrPage.getByRole('alertdialog');
    await scopePanel.getByRole('button', { name: 'Use full profile', exact: true }).click();
    await expect(scopePanel).toBeHidden();
    await expect(hrPage.getByText('Release planning', { exact: false }).last()).toBeVisible();
    await applyAssistantWithPendingGuard(
      hrPage,
      hrPage.getByRole('textbox', { name: 'Title', exact: true }),
      hrPage.getByRole('button', { name: 'Start review', exact: true }),
    );
    await expect(hrPage.getByRole('button', { name: 'Start review', exact: true })).toBeEnabled();
    await actWithPendingGuard(
      hrPage,
      '**/performance-reviews/*/initiate',
      hrPage.getByRole('button', { name: 'Start review', exact: true }),
      hrPage.getByRole('textbox', { name: 'Title', exact: true }),
    );
    await expect(hrPage.getByRole('button', { name: 'Start review', exact: true })).toBeHidden();
    review = await body<Schema['PerformanceReviewDetail']>(await hr.request.get(path));
    expect(review.state).toBe('Assessing');
    const employeePage = await employee.newPage();
    const inboxUrl = employeeOrigin + root + '/inbox';
    const assessmentCard = (page: Page, stage: string) =>
      page.getByRole('button', { name: /Performance assessment/ }).filter({ hasText: stage });
    const workspace = (page: Page) => page.getByRole('region', { name: 'Task workspace' });
    const resume = (page: Page) =>
      page.getByRole('link', { name: 'Resume assessment', exact: true });
    await employeePage.goto(inboxUrl);
    await assessmentCard(employeePage, 'Self-assessment').click();
    await expect(workspace(employeePage)).toContainText('0 of 2 skills recorded');
    await resume(employeePage).click();
    await expect(
      employeePage.getByRole('tab', { name: 'Assessments', exact: true }),
    ).toHaveAttribute('aria-selected', 'true');
    await employeePage
      .getByRole('button', { name: 'Prepare from recorded work', exact: true })
      .click();
    const prepare = employeePage.getByRole('alertdialog');
    await prepare.getByRole('button', { name: 'Prepare from recorded work', exact: true }).click();
    await expect(prepare).toBeHidden();
    await employeePage
      .getByRole('region', { name: 'My assessment', exact: true })
      .getByRole('button', { name: 'Rollback ability', exact: true })
      .click();
    const selfPanel = employeePage.getByRole('dialog');
    await expect(selfPanel.getByRole('textbox', { name: 'Assessment', exact: true })).toHaveValue(
      /Recovery practice notes retained/,
    );
    await expect(selfPanel.getByRole('combobox', { name: 'Finding', exact: true })).toHaveValue(
      'Not assessed',
    );
    await selfPanel.getByRole('button', { name: 'Close', exact: true }).click();
    await employeePage
      .getByRole('textbox', { name: 'Overall conclusion', exact: true })
      .fill('Please assess my recorded work.');
    await expect(
      employeePage.getByRole('button', { name: 'Submit assessment', exact: true }),
    ).toBeEnabled();
    await employeePage.getByRole('button', { name: 'Check coverage', exact: true }).click();
    let coveragePanel = employeePage.getByRole('dialog', { name: 'Check coverage', exact: true });
    await expect(
      coveragePanel.getByRole('button', { name: 'Attach report', exact: true }),
    ).toBeEnabled();
    await coveragePanel.screenshot({ path: '.artifacts/review-coverage/self-mobile.png' });
    await coveragePanel.getByRole('button', { name: 'Close', exact: true }).click();
    await employeePage
      .getByRole('textbox', { name: 'Overall conclusion', exact: true })
      .fill('Please assess my updated recorded work.');
    await expect(employeePage.getByText('Outdated', { exact: true })).toBeVisible();
    await employeePage.getByRole('button', { name: 'Check coverage', exact: true }).click();
    coveragePanel = employeePage.getByRole('dialog', { name: 'Check coverage', exact: true });
    await expect(
      coveragePanel.getByRole('button', { name: 'Attach report', exact: true }),
    ).toBeEnabled();
    await coveragePanel.getByRole('button', { name: 'Attach report', exact: true }).click();
    await expect(
      coveragePanel.getByRole('button', { name: 'Attach report', exact: true }),
    ).toBeHidden();
    await coveragePanel.getByRole('button', { name: 'Close', exact: true }).click();
    await expect(
      employeePage.getByRole('button', { name: 'Submit assessment', exact: true }),
    ).toBeEnabled();
    await actWithPendingGuard(
      employeePage,
      '**/performance-reviews/*/participants/*/submit',
      employeePage.getByRole('button', { name: 'Submit assessment', exact: true }),
      employeePage.getByRole('textbox', { name: 'Overall conclusion', exact: true }),
    );
    await expectNoHorizontalOverflow(employeePage);
    await employeePage.getByRole('link', { name: 'Back to inbox', exact: true }).click();
    await expect(
      employeePage.getByText('You have no pending work.', { exact: true }),
    ).toBeVisible();

    const assessorPage = await assessor.newPage();
    const card = assessmentCard(assessorPage, 'Independent assessment');
    await assessorPage.goto(inboxUrl);
    await expect(card).toHaveCount(1);
    await card.click();
    await expect(workspace(assessorPage)).toContainText('0 of 2 skills recorded');
    const assignment = review.participants.find(
      (participant) => participant.person.userId === ready.sessions.reader.userId,
    )!;
    await expect(resume(assessorPage)).toHaveAttribute(
      'href',
      url + '?participantId=' + assignment.id,
    );
    await resume(assessorPage).click();
    const ownAssessment = assessorPage.getByRole('region', { name: 'My assessment', exact: true });
    const toReview = ownAssessment
      .getByText('To review', { exact: true })
      .filter({ visible: true });
    await expect(toReview).toHaveCount(2);
    await ownAssessment.getByRole('button', { name: 'Next to review', exact: true }).click();
    const nextPanel = assessorPage.getByRole('dialog');
    const firstSkill = await nextPanel.getByRole('heading', { level: 2 }).first().textContent();
    await nextPanel.getByRole('button', { name: 'Mark not assessed', exact: true }).click();
    await expectSaved(assessorPage);
    await nextPanel.getByRole('button', { name: 'Next to review', exact: true }).click();
    await expect(nextPanel.getByRole('heading', { level: 2 }).first()).not.toHaveText(firstSkill!);
    await nextPanel.getByRole('button', { name: 'Close', exact: true }).click();
    await assessorPage.getByRole('link', { name: 'Back to inbox', exact: true }).click();
    await card.click();
    await expect(workspace(assessorPage)).toContainText('1 of 2 skills recorded');
    await resume(assessorPage).click();
    await expect(toReview).toHaveCount(1);
    await applyAssistantWithPendingGuard(
      assessorPage,
      assessorPage.getByRole('textbox', { name: 'Overall conclusion', exact: true }),
      assessorPage.getByRole('button', { name: 'Submit assessment', exact: true }),
    );
    const assessmentNames = [skill, second]
      .sort((a, b) => b.slug.localeCompare(a.slug))
      .map((item) => item.draft?.content.name ?? item.published?.content.name ?? '');
    for (const name of assessmentNames) {
      await assessorPage
        .getByRole('region', { name: 'My assessment', exact: true })
        .getByRole('button', { name, exact: true })
        .click();
      const panel = assessorPage.getByRole('dialog');
      await panel
        .getByRole('textbox', { name: 'Assessment', exact: true })
        .fill('Observed a practical recovery exercise.');
      await expectSaved(assessorPage);
      await choose(panel, 'Finding', 'Demonstrated');
      await choose(panel, 'Assessed level', 'Basic');
      await panel
        .getByRole('checkbox', { name: 'Basic · Demonstrate recovery.', exact: true })
        .check();
      await expectSaved(assessorPage);
      await panel.getByRole('button', { name: 'Close', exact: true }).click();
    }
    await assessorPage
      .getByRole('textbox', { name: 'Overall conclusion', exact: true })
      .fill('The basic ability was demonstrated.');
    await expect(
      assessorPage.getByRole('button', { name: 'Submit assessment', exact: true }),
    ).toBeEnabled();
    await assessorPage.getByRole('button', { name: 'Submit assessment', exact: true }).click();
    await expect(
      assessorPage.getByText('Your assessment was submitted.', { exact: true }),
    ).toBeVisible();
    await assessorPage.getByRole('link', { name: 'Back to inbox', exact: true }).click();
    await expect(
      assessorPage.getByText('You have no pending work.', { exact: true }),
    ).toBeVisible();
    const privateProgress = await body<Schema['PerformanceReviewDetail']>(
      await employee.request.get(path),
    );
    expect(privateProgress.consolidation).toBeNull();
    expect(
      privateProgress.contributions.every(
        (c) =>
          c.participantId ===
          review.participants.find((p) => p.person.userId === ready.sessions.maintainer.userId)!.id,
      ),
    ).toBe(true);
    await hrPage.goto(url);
    await hrPage.getByRole('tab', { name: 'Result', exact: true }).click();
    for (const name of assessmentNames) {
      await hrPage.getByRole('button', { name, exact: true }).click();
      const panel = hrPage.getByRole('dialog');
      await choose(panel, 'Finding', 'Demonstrated');
      await choose(panel, 'Assessed level', 'Basic');
      await panel
        .getByRole('textbox', { name: 'Assessment', exact: true })
        .fill('Human observations support the complete basic level.');
      await panel
        .getByRole('checkbox', { name: 'Basic · Demonstrate recovery.', exact: true })
        .check();
      await choose(panel, 'Current standing', 'Confirm assessed level');
      await expectSaved(hrPage);
      await panel.getByRole('button', { name: 'Close', exact: true }).click();
    }
    await hrPage
      .getByRole('textbox', { name: 'Overall conclusion', exact: true })
      .fill('Confirm the current level; continue planning future growth.');
    await expect(
      hrPage.getByRole('button', { name: 'Request approval', exact: true }),
    ).toBeEnabled();
    await hrPage.getByRole('button', { name: 'Prepare from recorded work', exact: true }).click();
    const include = hrPage.getByRole('alertdialog');
    await include.getByRole('button', { name: 'Prepare from recorded work', exact: true }).click();
    const proposalsPanel = hrPage.getByRole('dialog', {
      name: 'Experience proposals',
      exact: true,
    });
    await expect(
      proposalsPanel.getByRole('cell', { name: 'Rollback ability', exact: true }),
    ).toBeVisible();
    await expect(
      proposalsPanel.getByRole('cell', { name: 'Release planning', exact: true }),
    ).toBeVisible();
    await proposalsPanel.screenshot({
      path: '.artifacts/review-coverage/experience-proposals-desktop.png',
    });
    await proposalsPanel.getByRole('button', { name: 'Apply proposals (2)', exact: true }).click();
    await expect(proposalsPanel).toBeHidden();
    await hrPage.getByRole('button', { name: 'Check coverage', exact: true }).click();
    const combinedCoverage = hrPage.getByRole('dialog', { name: 'Check coverage', exact: true });
    await expect(
      combinedCoverage.getByRole('button', { name: 'Attach report', exact: true }),
    ).toBeEnabled();
    await combinedCoverage.getByRole('button', { name: 'Close', exact: true }).click();
    await hrPage
      .getByRole('textbox', { name: 'Overall conclusion', exact: true })
      .fill(
        'Confirm the current level; continue planning future growth. Reviewed recorded experience.',
      );
    await expect(hrPage.getByText('Outdated', { exact: true }).first()).toBeVisible();
    await hrPage.getByRole('button', { name: 'Check coverage', exact: true }).click();
    await expect(
      combinedCoverage.getByRole('button', { name: 'Attach report', exact: true }),
    ).toBeEnabled();
    await combinedCoverage.screenshot({
      path: '.artifacts/review-coverage/consolidation-desktop.png',
    });
    await combinedCoverage.getByRole('button', { name: 'Attach report', exact: true }).click();
    await expect(
      combinedCoverage.getByRole('button', { name: 'Attach report', exact: true }),
    ).toBeHidden();
    await combinedCoverage.getByRole('button', { name: 'Close', exact: true }).click();
    await hrPage.getByRole('button', { name: 'Request approval', exact: true }).click();
    await hrPage.getByRole('tab', { name: 'Progress', exact: true }).click();
    await hrPage.getByRole('button', { name: 'Approve and close', exact: true }).click();
    await expect(
      hrPage.getByText(
        'Approved result. Confirmed skill levels are updated. Your roadmap remains a separate development plan.',
        { exact: true },
      ),
    ).toBeVisible();
    await expectNoHorizontalOverflow(hrPage);
    await employeePage.goto(url);
    await employeePage.getByRole('tab', { name: 'Result', exact: true }).click();
    await expect(
      employeePage.getByRole('textbox', { name: 'Overall conclusion', exact: true }),
    ).toHaveValue(
      'Confirm the current level; continue planning future growth. Reviewed recorded experience.',
    );
    await expectNoHorizontalOverflow(employeePage);
    await hrPage.goto(personnelOrigin + root + '/people/' + person.slug);
    await hrPage.getByRole('tab', { name: 'Confirmed skills', exact: true }).click();
    await expect(
      hrPage.getByRole('tab', { name: 'Confirmed skills', exact: true }),
    ).toHaveAttribute('aria-selected', 'true');
    await expect(hrPage.getByRole('cell', { name: 'Rollback ability', exact: true })).toBeVisible();
    await expect(hrPage.getByRole('cell', { name: 'Basic', exact: true })).toHaveCount(2);
    const totals = await body<Schema['ExperienceWorkspace']>(
      await employee.request.get(api + '/growth/me/experience/workspace'),
    );
    expect(totals.confirmed).toHaveLength(2);
    expect(totals.confirmed.every((item) => item.xp === 1)).toBe(true);
    await employeePage.goto(growthOrigin + root + '/roadmap');
    await employeePage.getByRole('button', { name: 'Archive roadmap', exact: true }).click();
    const archive = employeePage.getByRole('alertdialog');
    await expect(
      archive.getByText('Unfinished objectives: 1. They will remain in this archived plan.', {
        exact: true,
      }),
    ).toBeVisible();
    await archive.getByRole('button', { name: 'Archive roadmap', exact: true }).click();
    await expect(archive).toBeHidden();
    expect(
      (await body<Schema['PerformanceReviewDetail']>(await employee.request.get(path))).state,
    ).toBe('Closed');
    let next = await body<Schema['PerformanceReviewDetail']>(
      await hr.request.post(api + '/growth/performance-reviews', {
        headers: auth,
        data: { personSlug: person.slug },
      }),
    );
    const nextPath = `${api}/growth/performance-reviews/${next.id}`;
    next = await body<Schema['PerformanceReviewDetail']>(
      await hr.request.put(nextPath + '/preparation', {
        headers: auth,
        data: {
          expectedVersion: next.version,
          content: {
            ...review.preparation,
            title: 'Revisit current standing',
            skills: [
              { skillSlug: skill.slug, revision: 1, targetLevelKey: 'basic', pointKeys: [] },
              { skillSlug: second.slug, revision: 1, targetLevelKey: 'basic', pointKeys: [] },
            ],
          },
        },
      }),
    );
    next = await body<Schema['PerformanceReviewDetail']>(
      await hr.request.post(nextPath + '/initiate', {
        headers: auth,
        data: { expectedVersion: next.version },
      }),
    );
    await employeePage.goto(growthOrigin + root + '/performance-reviews/' + next.id);
    await employeePage
      .getByRole('checkbox', { name: 'Select Rollback ability', exact: true })
      .check();
    await employeePage
      .getByRole('checkbox', { name: 'Select Release planning', exact: true })
      .check();
    await employeePage.getByRole('button', { name: 'Carry forward (2)', exact: true }).click();
    await expectSaved(employeePage);
    let retained = await body<Schema['PerformanceReviewDetail']>(
      await employee.request.get(nextPath),
    );
    const ownId = retained.participants.find(
      (person) => person.person.userId === ready.sessions.maintainer.userId,
    )!.id;
    expect(
      retained.contributions
        .find((item) => item.participantId === ownId && !item.submittedAt)!
        .content.skills.every(
          (item) =>
            item.basis === 'CarriedForward' &&
            item.levelKey === null &&
            item.levelDecision === 'Retain',
        ),
    ).toBe(true);
    await employeePage
      .getByRole('region', { name: 'My assessment', exact: true })
      .getByRole('button', { name: 'Rollback ability', exact: true })
      .click();
    const previous = employeePage.getByRole('dialog');
    await previous.getByRole('button', { name: 'Reaffirm level', exact: true }).click();
    await expectSaved(employeePage);
    await previous.getByRole('button', { name: 'Close', exact: true }).click();
    retained = await body<Schema['PerformanceReviewDetail']>(await employee.request.get(nextPath));
    expect(
      retained.contributions
        .find((item) => item.participantId === ownId && !item.submittedAt)!
        .content.skills.find((item) => item.skillSlug === skill.slug)!.basis,
    ).toBe('Reaffirmed');
    const standing = await body<Schema['PersonSkillLevel'][]>(
      await hr.request.get(`${api}/personnel/people/${person.slug}/skill-levels`),
    );
    expect(standing.every((item) => item.reviewId === review.id)).toBe(true);
    next = await body<Schema['PerformanceReviewDetail']>(await hr.request.get(nextPath));
    await body(
      await hr.request.post(nextPath + '/cancel', {
        headers: auth,
        data: {
          expectedVersion: next.version,
          reason: 'Reuse draft verified; retain the earlier approved review.',
        },
      }),
    );
  } finally {
    await Promise.all(contexts.map((context) => context.close()));
    await rm(directory, { recursive: true, force: true });
  }
});
