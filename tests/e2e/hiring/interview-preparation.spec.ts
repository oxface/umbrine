import { deferred, expectScreen, expectSaved } from '../readiness';
import { newAppContext, expect, test, type APIResponse } from '../fixtures';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { copyFile, chmod, mkdir, readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import {
  browserFixtureDirectory,
  organizationOrigin,
  personnelOrigin,
  hiringOrigin,
  growthOrigin,
} from '../environment';
import { fundOrganization } from '../workforce';
import { expectNoHorizontalOverflow } from '../layout';
import type { components } from '../../../packages/api-client/src/generated/api';
type Schema = components['schemas'];
const execute = promisify(execFile);
async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}
test('Candidate interview preparation selects named people and published material, preserves history and works on mobile @smoke', async ({
  browser,
}) => {
  test.setTimeout(300000);
  const stamp = Date.now();
  const directory = browserFixtureDirectory('preparation', stamp);
  await mkdir('.artifacts/hiring/preparation', { recursive: true });
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'hiring',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Interview preparation ${stamp}`,
        UMBRINE_REVIEW_ORGANIZATION_ORIGIN: organizationOrigin,
        UMBRINE_REVIEW_PERSONNEL_ORIGIN: personnelOrigin,
        UMBRINE_REVIEW_HIRING_ORIGIN: hiringOrigin,
        UMBRINE_REVIEW_GROWTH_ORIGIN: growthOrigin,
        UMBRINE_REVIEW_IDENTITY_ORIGIN: process.env.UMBRINE_E2E_IDENTITY_ORIGIN,
      },
    }).catch(async (error: unknown) => {
      const evidence = '.artifacts/hiring/preparation/setup-failure.json';
      await copyFile(join(directory, 'failure.json'), evidence)
        .then(() => chmod(evidence, 0o600))
        .catch(() => undefined);
      throw error;
    });
    const ready = JSON.parse(await readFile(join(directory, 'ready.json'), 'utf8')) as {
      organizationSlug: string;
      sessions: Record<string, { path: string; userId: string }>;
    };
    const context = await newAppContext(browser, {
      storageState: ready.sessions.owner!.path,
    });
    try {
      const page = await context.newPage();
      const organizationSlug = ready.organizationSlug;
      await fundOrganization(browser, organizationSlug);
      const root = `${hiringOrigin}/api/organizations/${organizationSlug}`;
      const prefix = `${root}/hiring`;
      const session = await body<{ csrfToken: string; user: { id: string } }>(
        await page.request.get(`${hiringOrigin}/api/session`),
      );
      const headers = { 'X-CSRF-TOKEN': session.csrfToken };
      const methodsUrl = `${hiringOrigin}/organizations/${organizationSlug}/settings/interview-methods`;
      await page.goto(methodsUrl);
      const organizationMethod = page.getByRole('region', {
        name: 'Organization method',
        exact: true,
      });
      const personalMethod = page.getByRole('region', { name: 'My interview method', exact: true });
      await organizationMethod
        .getByRole('textbox', { name: 'Method instructions', exact: true })
        .fill('Preserve section handoffs and ten minutes for candidate questions.');
      await expect(organizationMethod).toContainText('Method saved');
      await expect
        .poll(
          async () =>
            (
              await body<Schema['InterviewMethodProfile']>(
                await page.request.get(`${prefix}/interview-methods/organization`),
              )
            ).instructions,
        )
        .toBe('Preserve section handoffs and ten minutes for candidate questions.');
      await personalMethod
        .getByRole('textbox', { name: 'Method instructions', exact: true })
        .fill(
          'Use a short experience-led opener, conditional deeper probes and a neutral fallback.',
        );
      await expect(personalMethod).toContainText('Method saved');
      await expect
        .poll(
          async () =>
            (
              await body<Schema['InterviewMethodProfile']>(
                await page.request.get(`${prefix}/interview-methods/personal`),
              )
            ).instructions,
        )
        .toBe(
          'Use a short experience-led opener, conditional deeper probes and a neutral fallback.',
        );
      await page.reload();
      await expect(
        personalMethod.getByRole('textbox', { name: 'Method instructions', exact: true }),
      ).toHaveValue(
        'Use a short experience-led opener, conditional deeper probes and a neutral fallback.',
      );
      await page.screenshot({
        path: '.artifacts/hiring/preparation/interview-methods-desktop.png',
        fullPage: true,
      });
      await body(
        await page.request.put(`${root}/business-grants/${session.user.id}`, {
          headers,
          data: { permission: 'hiring.considerations.decide', isGranted: true, expectedVersion: 0 },
        }),
      );
      let criterion = await body<Schema['CriterionDetail']>(
        await page.request.post(`${prefix}/criteria`, { headers }),
      );
      criterion = await body<Schema['CriterionDetail']>(
        await page.request.put(`${prefix}/criteria/${criterion.slug}/draft`, {
          headers,
          data: {
            expectedVersion: criterion.version,
            context: '',
            content: {
              ...criterion.draft!.content,
              name: 'Preparation backend',
              description: 'Build reliable APIs.',
              levels: criterion.draft!.content.levels.map((level) => ({
                ...level,
                description: `Observable ${level.label} evidence.`,
              })),
            },
          },
        }),
      );
      criterion = await body<Schema['CriterionDetail']>(
        await page.request.post(`${prefix}/criteria/${criterion.slug}/publish`, {
          headers,
          data: { expectedVersion: criterion.version },
        }),
      );
      let person = await body<Schema['PersonDetail']>(
        await page.request.post(`${root}/personnel/people`, {
          headers,
          data: { displayName: 'Preparation interviewer', contactEmail: null },
        }),
      );
      person = await body<Schema['PersonDetail']>(
        await page.request.post(`${root}/personnel/people/${person.slug}/apply`, {
          headers,
          data: { expectedVersion: person.version },
        }),
      );
      const profile = await body<Schema['InterviewerExpertiseDetail']>(
        await page.request.post(`${prefix}/interviewers`, {
          headers,
          data: { personId: person.id },
        }),
      );
      const qualification = await body<Schema['InterviewerQualificationSource']>(
        await page.request.get(`${prefix}/interviewers/qualification-source/${criterion.slug}/1`),
      );
      await body(
        await page.request.put(`${prefix}/interviewers/${person.slug}`, {
          headers,
          data: {
            expectedVersion: profile.version,
            isAcceptingInterviews: true,
            technologies: ['.NET'],
            notes: '',
            qualifications: [
              {
                criterionSlug: criterion.slug,
                revision: 1,
                maximumLevelKey: criterion.published!.content.levels.at(-1)!.key,
                rubricFingerprint: qualification.rubricFingerprint,
              },
            ],
          },
        }),
      );
      let opening = await body<Schema['OpeningDetail']>(
        await page.request.post(`${prefix}/openings`, { headers }),
      );
      opening = await body<Schema['OpeningDetail']>(
        await page.request.put(`${prefix}/openings/${opening.slug}/draft`, {
          headers,
          data: {
            expectedVersion: opening.version,
            expectedSourceVersion: opening.sourceVersion,
            content: {
              ...opening.draft,
              name: 'Prepared backend engineer',
              additionalCriteria: [{ criterionSlug: criterion.slug, revision: 1 }],
            },
          },
        }),
      );
      await body(
        await page.request.put(`${prefix}/openings/${opening.slug}/interviewers`, {
          headers,
          data: { expectedVersion: 0, personIds: [person.id] },
        }),
      );
      let blueprint = await body<Schema['OpeningBlueprintDetail']>(
        await page.request.get(`${prefix}/openings/${opening.slug}/blueprint`),
      );
      blueprint = await body<Schema['OpeningBlueprintDetail']>(
        await page.request.put(`${prefix}/openings/${opening.slug}/blueprint`, {
          headers,
          data: {
            expectedVersion: blueprint.version,
            expectedSourceVersion: blueprint.sourceVersion,
            context: '',
            content: {
              name: 'Candidate interview',
              description: '',
              totalMinutes: 30,
              sections: [
                {
                  key: 'intro',
                  title: 'Introduction',
                  objective: 'Meet each other',
                  responsibility: 'PM',
                  minutes: 5,
                  criterionSlugs: [],
                },
                {
                  key: 'tech.apis',
                  title: 'Technical discussion',
                  objective: 'Explore APIs',
                  responsibility: 'Technical interviewer',
                  minutes: 25,
                  criterionSlugs: [criterion.slug],
                },
              ],
            },
          },
        }),
      );
      let item = await body<Schema['InterviewContentDetail']>(
        await page.request.post(`${prefix}/interview-content?kind=Question`, { headers }),
      );
      item = await body<Schema['InterviewContentDetail']>(
        await page.request.put(`${prefix}/interview-content/${item.slug}/draft`, {
          headers,
          data: {
            expectedVersion: item.version,
            context: '',
            content: {
              kind: 'Question',
              text: {
                name: 'Idempotency and retries',
                prompt: 'How would you make an operation idempotent?',
                concepts: 'Retries',
                positiveSignals: 'Explains duplicate handling',
                redFlags: 'Ignores duplicates',
                followUps: 'How would you test it?',
                estimatedMinutes: 9,
                technologyContext: '.NET',
              },
              criteria: [{ criterionSlug: criterion.slug, revision: 1, levelGuidance: [] }],
            },
          },
        }),
      );
      item = await body<Schema['InterviewContentDetail']>(
        await page.request.post(`${prefix}/interview-content/${item.slug}/publish`, {
          headers,
          data: { expectedVersion: item.version, expectedSourceVersion: item.sourceVersion },
        }),
      );
      const candidate = await body<Schema['ConsiderationDetail']>(
        await page.request.post(`${prefix}/considerations/register-candidate`, {
          headers,
          data: {
            openingSlug: opening.slug,
            profile: {
              name: 'Prepared candidate',
              email: 'prepared@example.test',
              externalReference: '',
              externalSystem: '',
            },
            sources: { cvText: 'Reports building APIs.', backgroundNotes: '' },
            includeBackgroundNotes: false,
          },
        }),
      );
      await page.goto(
        `${hiringOrigin}/organizations/${organizationSlug}/considerations/${candidate.slug}`,
      );
      await page.getByRole('tab', { name: 'Interview preparation', exact: true }).click();
      const tech = page.getByRole('region', { name: 'Technical discussion', exact: true });
      await expect(tech.getByRole('button', { name: 'Add material', exact: true })).toBeDisabled();
      await tech.getByRole('checkbox', { name: 'Preparation interviewer', exact: false }).check();
      await expect(
        tech.getByRole('combobox', { name: 'Select material for', exact: true }),
      ).toHaveCount(0);
      await expect(tech).toContainText('Material assigned to Preparation interviewer');
      await tech.getByRole('button', { name: 'Add material', exact: true }).click();
      const picker = page.getByRole('dialog', { name: 'Add material', exact: true });
      await picker
        .getByRole('textbox', { name: 'Find eligible questions or exercises', exact: true })
        .fill('Idempotency');
      await expect(picker.getByRole('table')).toHaveCount(0);
      expect((await picker.boundingBox())!.width).toBeGreaterThanOrEqual(500);
      await expect(picker.getByText('9 min', { exact: true })).toBeVisible();
      await expect(
        picker.getByRole('textbox', { name: 'Find eligible questions or exercises', exact: true }),
      ).toBeInViewport();
      await picker.screenshot({
        path: '.artifacts/hiring/preparation/material-picker-desktop.png',
      });
      await picker.getByRole('button', { name: 'Add material', exact: true }).click();
      await expect(picker.getByRole('button', { name: 'Added', exact: true })).toBeDisabled();
      await page.keyboard.press('Escape');
      await expect(
        tech.getByRole('link', { name: '1. Idempotency and retries', exact: true }),
      ).toBeVisible();
      await page.getByRole('button', { name: 'Save preparation', exact: true }).click();
      const preparationUrl = `${prefix}/considerations/${candidate.slug}/interview-preparation`;
      await expect
        .poll(
          async () =>
            (
              await body<Schema['InterviewPreparationDetail']>(
                await page.request.get(preparationUrl),
              )
            ).version,
        )
        .toBe(1);
      await expect(
        page.getByRole('region', { name: 'Preparation checks', exact: true }),
      ).toContainText('Known eligible library time is below the section budget.');
      await expect(tech).toContainText('Planned material: 9 / 25 min');
      await expect(tech).toContainText('Criteria covered by material: 1 / 1');
      await expect(tech).toContainText(
        '16 min available for follow-ups, transitions or additional material.',
      );
      await expect(tech).not.toContainText('16 min not yet covered');
      const plannedMaterial = tech.getByRole('region', { name: 'Planned material', exact: true });
      const backupMaterial = tech.getByRole('region', { name: 'Backup material', exact: true });
      await expect(backupMaterial).toContainText('No backup material selected.');
      await plannedMaterial
        .getByRole('textbox', { name: 'Selection notes', exact: true })
        .fill('Use as an alternative when discussing retries.');
      await plannedMaterial.getByRole('button', { name: 'Move to backup', exact: true }).click();
      await expect(plannedMaterial).toContainText('No planned material selected.');
      await expect(
        backupMaterial.getByRole('link', { name: '1. Idempotency and retries', exact: true }),
      ).toBeVisible();
      await expect(
        backupMaterial.getByRole('textbox', { name: 'Selection notes', exact: true }),
      ).toHaveValue('Use as an alternative when discussing retries.');
      await expect(tech).toContainText('Save to update these checks');
      await expect(tech).not.toContainText('Criteria covered by material: 1 / 1');
      await page.getByRole('button', { name: 'Save preparation', exact: true }).click();
      await expect(tech).toContainText('Planned material: 0 / 25 min');
      await expect(tech).toContainText('Criteria covered by material: 0 / 1');
      await expect(tech).toContainText('No eligible planned material for: Preparation backend');
      const savedBackup = await body<Schema['InterviewPreparationDetail']>(
        await page.request.get(preparationUrl),
      );
      expect(
        savedBackup.sections.find((section) => section.section.key === 'tech.apis')!.selection
          .materials[0],
      ).toMatchObject({
        slug: item.slug,
        revision: 1,
        personId: person.id,
        isBackup: true,
        rationale: 'Use as an alternative when discussing retries.',
      });
      await backupMaterial.getByRole('button', { name: 'Move to plan', exact: true }).click();
      await expect(backupMaterial).toContainText('No backup material selected.');
      await expect(
        plannedMaterial.getByRole('textbox', { name: 'Selection notes', exact: true }),
      ).toHaveValue('Use as an alternative when discussing retries.');
      await page.getByRole('button', { name: 'Save preparation', exact: true }).click();
      await expect(tech).toContainText('Planned material: 9 / 25 min');
      const assistant = page.getByRole('region', { name: 'Drafting assistant', exact: true });
      await expect(assistant).toBeHidden();
      await expect(
        page.getByRole('status').filter({ hasText: 'Sections with saved preparation warnings:' }),
      ).toBeVisible();
      await page.getByRole('link', { name: 'View preparation checks', exact: true }).click();
      await expect(
        page.getByRole('region', { name: 'Preparation checks', exact: true }),
      ).toBeInViewport();
      const layout = page.getByRole('group', { name: 'Authoring layout', exact: true });
      await layout.getByRole('button', { name: 'Split view', exact: true }).click();
      await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
      await expect(
        assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
      ).toBeEnabled({ timeout: 60000 });
      await expect(assistant).toContainText(
        'Known eligible library time is below the section budget.',
      );
      // A page reload must restore the native pending review and private visible history.
      await page.reload();
      await page.getByRole('tab', { name: 'Interview preparation', exact: true }).click();
      await layout.getByRole('button', { name: 'Split view', exact: true }).click();
      await expect(
        assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
      ).toBeEnabled();
      await assistant
        .getByRole('textbox', { name: 'Instructions', exact: true })
        .fill('Keep time for discussing failure recovery.');
      await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
      await expect(
        assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
      ).toBeEnabled({ timeout: 60000 });
      await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
      await expect
        .poll(
          async () =>
            (
              await body<Schema['InterviewPreparationDetail']>(
                await page.request.get(preparationUrl),
              )
            ).version,
        )
        .toBe(4);
      await expect(
        page.getByRole('status').filter({ hasText: 'Sections with saved preparation warnings:' }),
      ).toBeVisible();
      await expect(
        tech.getByRole('textbox', { name: 'Delivery notes', exact: true }),
      ).not.toHaveValue('');
      await page.getByRole('tab', { name: 'History', exact: true }).click();
      await expect(
        page.getByRole('heading', { name: 'Interview preparation saved', exact: true }),
      ).toHaveCount(4);
      await expect(page.getByRole('region', { name: 'History', exact: true })).toContainText(
        'Preparation interviewer',
      );
      await page.getByRole('tab', { name: 'Candidate brief', exact: true }).click();
      const screening = page.getByRole('region', { name: 'Screening decision', exact: true });
      await expect(screening).toContainText('Awaiting screening decision');
      await screening.getByRole('button', { name: 'Reject for this Opening', exact: true }).click();
      const decision = page.getByRole('alertdialog', {
        name: 'Reject for this Opening',
        exact: true,
      });
      await expect(
        decision.getByRole('button', { name: 'Record decision', exact: true }),
      ).toBeDisabled();
      await decision
        .getByRole('textbox', { name: 'Decision reason', exact: true })
        .fill('Human review found insufficient relevant evidence.');
      await decision.getByRole('button', { name: 'Record decision', exact: true }).click();
      await expect(decision).toBeHidden();
      await expect(screening).toContainText('Human review found insufficient relevant evidence.');
      await screening.getByRole('button', { name: 'Proceed to interview', exact: true }).click();
      const reconsider = page.getByRole('alertdialog', {
        name: 'Proceed to interview',
        exact: true,
      });
      await expect(
        reconsider.getByRole('button', { name: 'Record decision', exact: true }),
      ).toBeDisabled();
      await reconsider
        .getByRole('textbox', { name: 'Decision reason', exact: true })
        .fill('Additional evidence reviewed by the recruiter.');
      await reconsider.getByRole('button', { name: 'Record decision', exact: true }).click();
      await expect(reconsider).toBeHidden();
      await screening.screenshot({ path: '.artifacts/hiring/preparation/screening-desktop.png' });
      await page.getByRole('tab', { name: 'History', exact: true }).click();
      await expect(
        page.getByRole('heading', { name: 'Screening decision recorded', exact: true }),
      ).toHaveCount(2);
      await page.getByRole('tab', { name: 'Interview preparation', exact: true }).click();
      const checks = page.getByRole('region', { name: 'Preparation checks', exact: true }).first();
      await checks.getByRole('link', { name: 'Prepare material:', exact: false }).first().click();
      await expect(page.getByText('Check the Library tab', { exact: false })).toBeVisible();
      await page.getByRole('tab', { name: 'Draft several items', exact: true }).click();
      await page
        .getByRole('button', {
          name: 'Use settings',
          exact: true,
        })
        .click();
      await expect(
        page.getByRole('textbox', { name: 'Background notes', exact: true }),
      ).toHaveValue(/25 minutes shared across 1 criteria/);
      await expect(
        page.getByRole('textbox', { name: 'Background notes', exact: true }),
      ).not.toHaveValue(/Reports building APIs/);
      const batchAssistant = page.getByRole('region', { name: 'Drafting assistant', exact: true });
      await expect(
        batchAssistant.getByRole('textbox', {
          name: 'Additional instructions (optional)',
          exact: true,
        }),
      ).toHaveValue('');
      await batchAssistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
      await expect(
        batchAssistant.getByRole('button', { name: 'Apply proposal', exact: true }),
      ).toBeEnabled({ timeout: 60000 });
      // Reload preserves the existing proposal; visiting from a gap never replaces it.
      await page.reload();
      await page.getByRole('tab', { name: 'Draft several items', exact: true }).click();
      await expect(
        batchAssistant.getByRole('button', { name: 'Apply proposal', exact: true }),
      ).toBeEnabled();
      await batchAssistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
      await expect(
        page.getByRole('heading', { name: 'Created drafts', exact: true }),
      ).toBeVisible();
      const handoffUrl = page.url();
      const appliedBatch = await body<Schema['InterviewContentBatch']>(
        await page.request.get(
          `${prefix}/interview-content/batches/latest?criterionSlug=${criterion.slug}`,
        ),
      );
      const created = appliedBatch.createdDrafts[0]!;
      await page.getByRole('link', { name: created.name, exact: true }).click();
      await page.getByRole('button', { name: 'Publish revision', exact: true }).click();
      await expect(page.getByText('Revision 1 published', { exact: true })).toBeVisible();
      await page.goto(handoffUrl);
      await page
        .getByRole('link', { name: 'Return to interview preparation', exact: false })
        .click();
      await expect(
        page.getByRole('tab', { name: 'Interview preparation', exact: true }),
      ).toHaveAttribute('aria-selected', 'true');
      await page.getByRole('button', { name: 'Refresh sources', exact: true }).click();
      await page.getByRole('button', { name: 'Save preparation', exact: true }).click();
      await expect
        .poll(
          async () =>
            (
              await body<Schema['InterviewPreparationDetail']>(
                await page.request.get(preparationUrl),
              )
            ).version,
        )
        .toBe(5);
      const eligible = await body<{ items: Schema['PreparationMaterial'][] }>(
        await page.request.get(
          `${preparationUrl}/materials?sectionKey=tech.apis&personId=${person.id}&pageIndex=0&pageSize=25`,
        ),
      );
      expect(eligible.items.map((item) => item.slug)).toContain(created.slug);
      expect(eligible.items.map((item) => item.slug)).not.toContain(
        appliedBatch.createdDrafts[1]!.slug,
      );
      await page.screenshot({ path: '.artifacts/hiring/preparation/desktop.png', fullPage: true });
      await page.setViewportSize({ width: 390, height: 844 });
      await page
        .getByRole('group', { name: 'Authoring workspace', exact: true })
        .getByRole('button', { name: 'Assistant', exact: true })
        .click();
      await expect(assistant).toBeVisible();
      await page
        .getByRole('group', { name: 'Authoring workspace', exact: true })
        .getByRole('button', { name: 'Interview preparation', exact: true })
        .click();
      await plannedMaterial.getByRole('button', { name: 'Move to backup', exact: true }).click();
      await expect(
        backupMaterial.getByRole('button', { name: 'Move to plan', exact: true }),
      ).toBeVisible();
      await backupMaterial.getByRole('button', { name: 'Move to plan', exact: true }).click();
      await plannedMaterial.getByRole('button', { name: 'Move to backup', exact: true }).click();
      await expect(
        backupMaterial.getByRole('button', { name: 'Move to plan', exact: true }),
      ).toBeVisible();
      await backupMaterial.getByRole('button', { name: 'Move to plan', exact: true }).click();
      await tech.getByRole('button', { name: 'Add material', exact: true }).click();
      await expect(
        picker.getByRole('textbox', { name: 'Find eligible questions or exercises', exact: true }),
      ).toBeInViewport();
      expect(await picker.evaluate((element) => element.scrollWidth <= element.clientWidth)).toBe(
        true,
      );
      await picker.screenshot({ path: '.artifacts/hiring/preparation/material-picker-mobile.png' });
      await page.keyboard.press('Escape');
      await expect(
        tech.getByRole('button', { name: 'Remove Idempotency and retries', exact: true }),
      ).toBeEnabled();
      await tech
        .getByRole('button', { name: 'Remove Idempotency and retries', exact: true })
        .click();
      await page.getByRole('button', { name: 'Discard unsaved changes', exact: true }).click();
      const discard = page.getByRole('alertdialog', {
        name: 'Discard unsaved changes',
        exact: true,
      });
      await discard.getByRole('button', { name: 'Discard unsaved changes', exact: true }).click();
      await expect(
        tech.getByRole('link', { name: '1. Idempotency and retries', exact: true }),
      ).toBeVisible();
      await page.screenshot({ path: '.artifacts/hiring/preparation/mobile.png', fullPage: true });
      await expectNoHorizontalOverflow(page);
      await page.setViewportSize({ width: 320, height: 844 });
      await expectNoHorizontalOverflow(page);
      await page.screenshot({
        path: '.artifacts/hiring/preparation/mobile-narrow.png',
        fullPage: true,
      });
      await page.setViewportSize({ width: 390, height: 844 });
      await page.getByRole('tab', { name: 'Candidate brief', exact: true }).click();
      await screening.screenshot({ path: '.artifacts/hiring/preparation/screening-mobile.png' });
      await expectNoHorizontalOverflow(page);
      const reader = await newAppContext(browser, {
        storageState: ready.sessions.reader!.path,
      });
      try {
        expect((await reader.request.get(preparationUrl)).status()).toBe(404);
      } finally {
        await reader.close();
      }
      // The actual interview is explicitly shared, independently of candidate-case permissions.
      const people = await body<Schema['PersonSummary'][]>(
        await page.request.get(`${root}/personnel/people`),
      );
      const selectedPerson = people.find(
        (person) => person.displayName === 'Review Morgan Engineer',
      );
      expect(selectedPerson).toBeDefined();
      let sharedPerson = await body<Schema['PersonDetail']>(
        await page.request.get(`${root}/personnel/people/${selectedPerson!.slug}`),
      );
      sharedPerson = await body<Schema['PersonDetail']>(
        await page.request.put(`${root}/personnel/people/${sharedPerson.slug}/account`, {
          headers,
          data: { userId: ready.sessions.reader!.userId, expectedVersion: sharedPerson.version },
        }),
      );
      expect(sharedPerson.linkedAccount?.userId).toBe(ready.sessions.reader!.userId);
      const grants = await body<Schema['BusinessGrantAdministration']>(
        await page.request.get(`${root}/business-grants`),
      );
      for (const membership of grants.roleMemberships.filter(
        (item) => item.userId === ready.sessions.reader!.userId && item.isAssigned,
      )) {
        const role = grants.roles.find((item) => item.id === membership.roleId)!;
        await body(
          await page.request.put(
            `${root}/business-roles/${role.slug}/members/${membership.userId}`,
            { headers, data: { isAssigned: false, expectedVersion: membership.version } },
          ),
        );
      }
      await body(
        await page.request.post(`${prefix}/interviewers`, {
          headers,
          data: { personId: sharedPerson.id },
        }),
      );
      const currentPool = await body<Schema['OpeningInterviewerPoolDetail']>(
        await page.request.get(`${prefix}/openings/${opening.slug}/interviewers`),
      );
      await body(
        await page.request.put(`${prefix}/openings/${opening.slug}/interviewers`, {
          headers,
          data: { expectedVersion: currentPool.version, personIds: [person.id, sharedPerson.id] },
        }),
      );
      const briefUrl = `${prefix}/considerations/${candidate.slug}/brief`;
      const savedBrief = await body<Schema['CandidateBriefDetail']>(
        await page.request.get(briefUrl),
      );
      await body(
        await page.request.put(briefUrl, {
          headers,
          data: {
            expectedVersion: savedBrief.version,
            expectedSourceVersion: savedBrief.sourceVersion,
            content: {
              summary: 'Candidate reports backend API experience.',
              findings: [
                {
                  criterionSlug: criterion.slug,
                  evidence: 'Reports building APIs.',
                  toVerify: 'Verify retry and transaction boundaries.',
                  sourceKeys: ['cv'],
                  warnings: [],
                },
              ],
            },
          },
        }),
      );
      const currentPreparation = await body<Schema['InterviewPreparationDetail']>(
        await page.request.get(preparationUrl),
      );
      await body(
        await page.request.put(preparationUrl, {
          headers,
          data: {
            expectedVersion: currentPreparation.version,
            expectedSourceVersion: currentPreparation.sourceVersion,
            sections: currentPreparation.sections.map((section) => ({
              ...section.selection,
              materials:
                section.section.key === 'tech.apis' &&
                !section.selection.materials.some((material) => material.slug === created.slug)
                  ? [
                      ...section.selection.materials,
                      {
                        slug: created.slug,
                        revision: 1,
                        personId: person.id,
                        isBackup: true,
                        rationale: 'Fallback discussion topic',
                      },
                    ]
                  : section.selection.materials,
              participantIds: [...new Set([...section.selection.participantIds, sharedPerson.id])],
            })),
          },
        }),
      );
      await page.setViewportSize({ width: 1440, height: 1000 });
      await page.goto(
        `${hiringOrigin}/organizations/${organizationSlug}/considerations/${candidate.slug}?tab=preparation`,
      );
      await page.getByRole('tab', { name: 'Interview preparation', exact: true }).click();
      const adaptedMaterial = page
        .getByRole('group', { name: 'Selected material: Idempotency and retries', exact: true })
        .first();
      const discussionGuide =
        'Start from the reported API work; if no suitable example, use the lost-response scenario. In three minutes, check duplicate delivery only; implementation, races and test design remain unverified.';
      await adaptedMaterial
        .getByRole('textbox', { name: 'Discussion guide', exact: true })
        .fill(discussionGuide);
      await adaptedMaterial
        .getByRole('spinbutton', { name: 'Minutes planned for this use', exact: true })
        .fill('3');
      await page.getByRole('button', { name: 'Save preparation', exact: true }).click();
      await expect
        .poll(async () => {
          const saved = await body<Schema['InterviewPreparationDetail']>(
            await page.request.get(preparationUrl),
          );
          return saved.sections
            .flatMap((section) => section.selection.materials)
            .find((material) => material.slug === item.slug && !material.isBackup)?.plannedMinutes;
        })
        .toBe(3);
      await page.getByRole('tab', { name: 'Interviews', exact: true }).click();
      await page
        .getByRole('button', { name: 'Prepare candidate reference from brief', exact: true })
        .click();
      const referenceReview = page.getByRole('dialog', {
        name: 'Prepare candidate reference from brief',
        exact: true,
      });
      await expect(
        referenceReview.getByRole('region', { name: 'Shared reference preview', exact: true }),
      ).toContainText('Candidate reports backend API experience.');
      await referenceReview
        .getByRole('checkbox', { name: 'Preparation backend', exact: true })
        .check();
      await expect(referenceReview).toContainText('Verify retry and transaction boundaries.');
      await referenceReview
        .getByRole('button', { name: 'Use selected brief excerpts', exact: true })
        .click();
      const reviewedContext = await page
        .getByRole('textbox', { name: 'Shared interview context', exact: true })
        .inputValue();
      expect(reviewedContext).toContain('Reported evidence');
      await page
        .getByRole('textbox', { name: 'Shared interview context', exact: true })
        .fill(
          `${reviewedContext}\n\nVerify backend retry decisions; private source notes are not shared.`,
        );
      await page.getByRole('button', { name: 'Start interview session', exact: true }).click();
      await expectScreen(
        page,
        /\/interviews\/interview-/,
        page.getByRole('region', { name: 'Interview clock', exact: true }),
      );
      const interviewUrl = page.url();
      const interviewSlug = new URL(interviewUrl).pathname.split('/').filter(Boolean).at(-1)!;
      const interviewApi = `${prefix}/interviews/${interviewSlug}`;
      const retainedSession = await body<Schema['InterviewSessionDetail']>(
        await page.request.get(interviewApi),
      );
      const retainedMaterial = retainedSession.sections
        .flatMap((section) => section.materials)
        .find((material) => material.slug === item.slug && !material.isBackup);
      expect(retainedMaterial?.discussionGuide).toBe(discussionGuide);
      expect(retainedMaterial?.plannedMinutes).toBe(3);
      await page.getByRole('button', { name: 'Start clock', exact: true }).click();
      await expect(
        page.getByRole('region', { name: 'Interview clock', exact: true }),
      ).toContainText('Running');
      // Hold the server observation fixed: both displays must still advance on the same local tick.
      const timingSnapshot = await body<Schema['InterviewSessionDetail']>(
        await page.request.get(interviewApi),
      );
      await page.route(`**/interviews/${interviewSlug}`, (route) =>
        route.request().method() === 'GET'
          ? route.fulfill({ json: timingSnapshot })
          : route.continue(),
      );
      await expect(page.getByRole('timer', { name: 'Interview time', exact: true })).not.toHaveText(
        '0:00',
      );
      const displayedTimes = await page.getByRole('timer').allTextContents();
      expect(displayedTimes).toHaveLength(2);
      expect(displayedTimes[0]).toBe(displayedTimes[1]);
      await page.unroute(`**/interviews/${interviewSlug}`);
      await page.getByRole('button', { name: 'Pause', exact: true }).click();
      await expect(
        page.getByRole('region', { name: 'Interview clock', exact: true }),
      ).toContainText('Paused');
      await page.getByRole('button', { name: 'Next', exact: true }).click();
      const pausedTiming = await body<Schema['InterviewSessionDetail']>(
        await page.request.get(interviewApi),
      );
      expect(pausedTiming.timing.status).toBe(3);
      expect(pausedTiming.timing.slices).toHaveLength(1);
      await page.getByRole('button', { name: 'Continue interview', exact: true }).click();
      await page.getByRole('button', { name: 'Next', exact: true }).click();
      await page.getByRole('button', { name: 'Next', exact: true }).click();
      await page.getByRole('button', { name: 'Previous', exact: true }).click();
      await expect
        .poll(async () => {
          const current = await body<Schema['InterviewSessionDetail']>(
            await page.request.get(interviewApi),
          );
          return {
            slices: current.timing.slices.length,
            active: current.timing.slices.find((slice) => !slice.endedAt)?.materialSlug,
          };
        })
        .toEqual({ slices: 5, active: item.slug });
      await expect(page.getByRole('button', { name: 'Time this topic', exact: true })).toHaveCount(
        0,
      );
      await page.getByRole('button', { name: 'Edit candidate reference', exact: true }).click();
      const editReference = page.getByRole('dialog', {
        name: 'Edit candidate reference',
        exact: true,
      });
      await editReference
        .getByRole('textbox', { name: 'Shared interview context', exact: true })
        .fill(
          `${reviewedContext}\n\nVerify backend retry decisions; private source notes are not shared.\n\n### Relevant experience\n- Reported Acme Payments project: .NET APIs; ask about recovery ownership.`,
        );
      await editReference
        .getByRole('button', { name: 'Save shared reference', exact: true })
        .click();
      await expect(editReference).not.toBeVisible();
      await page.screenshot({
        path: '.artifacts/hiring/preparation/session-controls-organizer.png',
        fullPage: true,
      });
      await page
        .getByRole('textbox', { name: 'General notes', exact: true })
        .fill('Organizer private evidence');
      await expect
        .poll(
          async () =>
            (await body<Schema['InterviewNotes']>(await page.request.get(`${interviewApi}/notes`)))
              .generalNotes,
        )
        .toBe('Organizer private evidence');
      await page.getByRole('button', { name: 'Interview actions', exact: true }).click();
      await page.getByRole('menuitem', { name: 'Participants & sharing', exact: true }).click();
      const participantRow = page
        .getByTestId('interview-participant')
        .filter({ has: page.getByText('Review Morgan Engineer', { exact: true }) });
      await participantRow.getByRole('button', { name: 'Share interview', exact: true }).click();
      await expect(
        participantRow.getByRole('button', { name: 'Revoke access', exact: true }),
      ).toBeVisible();
      const participant = await newAppContext(browser, {
        storageState: ready.sessions.reader!.path,

        viewport: { width: 390, height: 844 },
      });
      try {
        const participantPage = await participant.newPage();
        await participantPage.clock.install();
        expect(
          await body<string[]>(await participantPage.request.get(`${root}/permissions`)),
        ).toEqual([]);
        await participantPage.goto(`${hiringOrigin}/organizations/${organizationSlug}/interviews`);
        await participantPage
          .getByRole('link', { name: 'Prepared candidate', exact: true })
          .click();
        await expect(
          participantPage.getByRole('region', { name: 'Interview clock', exact: true }),
        ).toContainText('Running');
        await expect(
          participantPage.getByRole('button', { name: 'Pause', exact: true }),
        ).toHaveCount(0);
        await participantPage
          .getByRole('button', { name: 'Candidate & general notes', exact: true })
          .click();
        const referencePanel = participantPage.getByRole('dialog', {
          name: 'Candidate & general notes',
          exact: true,
        });
        await expect(
          referencePanel.getByRole('region', { name: 'Candidate reference', exact: true }),
        ).toContainText('Candidate reports backend API experience.');
        await expect(
          referencePanel.getByRole('textbox', { name: 'General notes', exact: true }),
        ).toHaveValue('');
        await referencePanel
          .getByRole('textbox', { name: 'General notes', exact: true })
          .fill('Interviewer independent evidence');
        await participantPage.keyboard.press('Escape');
        await participantPage.getByRole('button', { name: 'Agenda', exact: true }).click();
        let agenda = participantPage.getByRole('navigation', { name: 'Agenda', exact: true });
        await agenda.getByRole('button', { name: 'Idempotency and retries', exact: false }).click();
        await expect(participantPage.getByText(discussionGuide, { exact: true })).toBeVisible();
        await participantPage
          .getByRole('button', { name: 'Reusable question or exercise', exact: true })
          .click();
        await expect(
          participantPage.getByText('How would you make an operation idempotent?', { exact: true }),
        ).toBeVisible();
        await expect(
          participantPage.getByRole('textbox', { name: 'Question notes', exact: true }),
        ).toHaveValue('');
        // Keep typing and navigate while an earlier save is in flight; acknowledgement must not replace newer edits.
        const savingNotes = deferred();
        const releaseNotes = deferred();
        let noteWrites = 0;
        await participantPage.route(`**/interviews/${interviewSlug}/notes`, async (route) => {
          if (route.request().method() === 'PUT' && ++noteWrites === 1) {
            savingNotes.resolve();
            await releaseNotes.promise;
          }
          await route.continue();
        });
        try {
          await participantPage
            .getByRole('textbox', { name: 'Question notes', exact: true })
            .fill('Discussed reliable retry boundaries.');
          await savingNotes.promise;
          await participantPage
            .getByRole('textbox', { name: 'Question notes', exact: true })
            .fill('Discussed reliable retry boundaries. Explained durable recovery.');
          await participantPage.getByRole('button', { name: 'Agenda', exact: true }).click();
          agenda = participantPage.getByRole('navigation', { name: 'Agenda', exact: true });
          await agenda
            .getByRole('button', {
              name: currentPreparation.sections.find(
                (section) => section.section.key === 'tech.apis',
              )!.section.title,
              exact: false,
            })
            .click();
          await participantPage
            .getByRole('textbox', { name: 'Section notes', exact: true })
            .fill('Unplanned discussion about failure testing.');
        } finally {
          releaseNotes.resolve();
        }
        await expect
          .poll(async () => {
            const notes = await body<Schema['InterviewNotes']>(
              await participantPage.request.get(`${interviewApi}/notes`),
            );
            return {
              general: notes.generalNotes,
              question: notes.evidence.find((note) => note.materialSlug === item.slug)?.text,
              section: notes.evidence.find(
                (note) => note.sectionKey === 'tech.apis' && note.materialSlug === null,
              )?.text,
            };
          })
          .toEqual({
            general: 'Interviewer independent evidence',
            question: 'Discussed reliable retry boundaries. Explained durable recovery.',
            section: 'Unplanned discussion about failure testing.',
          });
        // The server emits evidence fields in a different order from newly typed observations.
        // Acknowledgement must settle the form instead of repeatedly saving identical notes.
        const interviewControls = participantPage.getByRole('group', {
          name: 'Interview controls',
          exact: true,
        });
        await expectSaved(interviewControls);
        const settledNotes = await body<Schema['InterviewNotes']>(
          await participantPage.request.get(`${interviewApi}/notes`),
        );
        const settledWrites = noteWrites;
        await participantPage.clock.runFor(2400);
        expect(
          (
            await body<Schema['InterviewNotes']>(
              await participantPage.request.get(`${interviewApi}/notes`),
            )
          ).version,
        ).toBe(settledNotes.version);
        await expectSaved(interviewControls);
        expect(noteWrites).toBe(settledWrites);
        await participantPage.getByRole('button', { name: 'Agenda', exact: true }).click();
        agenda = participantPage.getByRole('navigation', { name: 'Agenda', exact: true });
        await participantPage
          .getByRole('dialog', { name: 'Agenda', exact: true })
          .getByRole('textbox', { name: 'Find a question or topic', exact: true })
          .fill('Idempotency');
        await expect(
          agenda.getByRole('button', { name: 'Idempotency and retries', exact: false }),
        ).toContainText('Idempotency');
        await agenda.getByRole('button', { name: 'Idempotency and retries', exact: false }).click();
        await participantPage.getByRole('button', { name: 'Agenda', exact: true }).click();
        agenda = participantPage.getByRole('navigation', { name: 'Agenda', exact: true });
        await participantPage
          .getByRole('dialog', { name: 'Agenda', exact: true })
          .getByRole('textbox', { name: 'Find a question or topic', exact: true })
          .fill('');
        await expect(
          agenda.getByRole('button', { name: created.name, exact: false }),
        ).toContainText('Backup material');
        await agenda.getByRole('button', { name: created.name, exact: false }).click();
        await participantPage
          .getByRole('textbox', { name: 'Question notes', exact: true })
          .fill('Optional alternative discussion.');
        await participantPage.getByRole('button', { name: 'Agenda', exact: true }).click();
        await participantPage
          .getByRole('navigation', { name: 'Agenda', exact: true })
          .getByRole('button', { name: 'Idempotency and retries', exact: false })
          .click();
        await expect
          .poll(
            async () =>
              (
                await body<Schema['InterviewNotes']>(
                  await participantPage.request.get(`${interviewApi}/notes`),
                )
              ).evidence.find((note) => note.materialSlug === created.slug)?.text,
          )
          .toBe('Optional alternative discussion.');
        await participantPage.reload();
        await expect(
          participantPage.getByRole('textbox', { name: 'Question notes', exact: true }),
        ).toHaveValue('Discussed reliable retry boundaries. Explained durable recovery.');
        const captured = await body<Schema['InterviewNotes']>(
          await participantPage.request.get(`${interviewApi}/notes`),
        );
        expect(captured.evidence.find((note) => note.materialSlug === item.slug)).toMatchObject({
          sectionKey: 'tech.apis',
          criterionSlug: criterion.slug,
        });
        await participantPage
          .getByRole('button', { name: 'Expand workspace', exact: true })
          .click();
        await expect(
          participantPage.getByRole('textbox', { name: 'Question notes', exact: true }),
        ).toHaveValue('Discussed reliable retry boundaries. Explained durable recovery.');
        await participantPage
          .getByRole('button', { name: 'Candidate & general notes', exact: true })
          .click();
        await expect(
          participantPage
            .getByRole('dialog', { name: 'Candidate & general notes', exact: true })
            .getByRole('textbox', { name: 'General notes', exact: true }),
        ).toHaveValue('Interviewer independent evidence');
        await participantPage.keyboard.press('Escape');
        await expect(
          participantPage.getByRole('button', { name: 'Exit expanded workspace', exact: true }),
        ).toBeVisible();
        await participantPage
          .getByRole('region', { name: 'Discussion reference', exact: true })
          .evaluate((element) => {
            element.scrollTop = 0;
          });
        await participantPage.screenshot({
          path: '.artifacts/hiring/preparation/session-notes-mobile.png',
          fullPage: true,
        });
        await expectNoHorizontalOverflow(participantPage);
        await participantPage
          .getByRole('button', { name: 'Exit expanded workspace', exact: true })
          .click();
        await expect(participantPage.getByRole('main')).toHaveAttribute('data-layout', 'workspace');
        await expect
          .poll(() =>
            participantPage.evaluate(
              () => document.documentElement.scrollHeight - window.innerHeight,
            ),
          )
          .toBeLessThanOrEqual(1);
        await participantPage.screenshot({
          path: '.artifacts/hiring/preparation/session-contained-mobile.png',
          fullPage: true,
        });
        await participantPage.setViewportSize({ width: 390, height: 600 });
        await expect
          .poll(() =>
            participantPage.evaluate(
              () => document.documentElement.scrollHeight <= window.innerHeight + 1,
            ),
          )
          .toBe(true);
        const compactNotes = await participantPage
          .getByRole('region', { name: 'Notes for this discussion', exact: true })
          .boundingBox();
        expect(compactNotes).not.toBeNull();
        expect(compactNotes!.height).toBeGreaterThanOrEqual(100);
        expect(compactNotes!.y + compactNotes!.height).toBeLessThanOrEqual(600);
        await participantPage.screenshot({
          path: '.artifacts/hiring/preparation/session-contained-compact.png',
          fullPage: true,
        });
        await participantPage.setViewportSize({ width: 390, height: 844 });
        await participantPage
          .getByRole('button', { name: 'Interview actions', exact: true })
          .click();
        await participantPage
          .getByRole('menuitem', { name: 'Interview plan', exact: true })
          .click();
        const retainedPlan = participantPage.getByRole('dialog', {
          name: 'Interview plan',
          exact: true,
        });
        await expect(
          retainedPlan.getByText(
            'Verify backend retry decisions; private source notes are not shared.',
            { exact: true },
          ),
        ).toBeVisible();
        await expect(
          retainedPlan.getByRole('heading', { name: 'Idempotency and retries', exact: true }),
        ).toBeVisible();
        await expect(
          participantPage.getByRole('link', { name: 'Open candidate case', exact: true }),
        ).toHaveCount(0);
        expect(
          (
            await participantPage.request.get(`${prefix}/considerations/${candidate.slug}`)
          ).status(),
        ).toBe(403);
        await participantPage.keyboard.press('Escape');
        await participantPage
          .getByRole('button', { name: 'Interview actions', exact: true })
          .click();
        await participantPage
          .getByRole('menuitem', { name: 'My note history', exact: true })
          .click();
        await expect(
          participantPage.getByText('Private notes saved', { exact: true }).first(),
        ).toBeVisible();
        await expect(
          participantPage.getByText('Organizer private evidence', { exact: true }),
        ).toHaveCount(0);
        await participantPage.setViewportSize({ width: 1440, height: 1000 });
        await participantPage
          .getByRole('dialog', { name: 'My note history', exact: true })
          .getByRole('button', { name: 'Close', exact: true })
          .click();
        await expect(participantPage.getByRole('tablist')).toHaveCount(0);
        const controls = await participantPage
          .getByRole('group', { name: 'Interview controls', exact: true })
          .boundingBox();
        expect(controls!.height).toBeLessThanOrEqual(80);
        await expect(
          participantPage.getByRole('textbox', { name: 'General notes', exact: true }),
        ).toHaveValue('Interviewer independent evidence');
        await expect(
          participantPage.getByRole('textbox', { name: 'Question notes', exact: true }),
        ).toHaveValue('Discussed reliable retry boundaries. Explained durable recovery.');
        const discussionReference = participantPage.getByRole('region', {
          name: 'Discussion reference',
          exact: true,
        });
        await expect(
          discussionReference.getByRole('textbox', { name: 'Question notes', exact: true }),
        ).toHaveCount(0);
        await discussionReference.evaluate((element) => {
          element.scrollTop = element.scrollHeight;
        });
        const pinnedNotes = await participantPage
          .getByRole('textbox', { name: 'Question notes', exact: true })
          .boundingBox();
        expect(pinnedNotes).not.toBeNull();
        expect(pinnedNotes!.y + pinnedNotes!.height).toBeLessThanOrEqual(1000);
        const workingWidth = await participantPage
          .getByRole('region', { name: 'Interview workspace', exact: true })
          .boundingBox();
        expect(workingWidth!.width).toBeGreaterThan(1350);
        await expect
          .poll(() =>
            participantPage.evaluate(
              () => document.documentElement.scrollHeight <= window.innerHeight + 1,
            ),
          )
          .toBe(true);
        await participantPage.screenshot({
          path: '.artifacts/hiring/preparation/session-notes-desktop.png',
          fullPage: true,
        });
        const ownerNotes = await body<Schema['InterviewNotes']>(
          await page.request.get(`${interviewApi}/notes`),
        );
        expect(ownerNotes.generalNotes).toBe('Organizer private evidence');
        expect(ownerNotes.evidence).toHaveLength(0);
        const unchangedClock = await body<Schema['InterviewSessionDetail']>(
          await page.request.get(interviewApi),
        );
        expect(unchangedClock.timing.slices).toHaveLength(5);
        expect(unchangedClock.timing.slices.find((slice) => !slice.endedAt)?.materialSlug).toBe(
          item.slug,
        );
        await test.step('Question timing warns near and at the budget without changing the shared clock', async () => {
          const currentTopic = unchangedClock.timing.slices.find((slice) => !slice.endedAt)!;
          const topic = unchangedClock.sections
            .flatMap((section) => section.materials)
            .find((material) => material.slug === currentTopic.materialSlug)!;
          const budget =
            Number(topic.plannedMinutes ?? topic.content.text.estimatedMinutes) * 60000;
          expect(budget).toBeGreaterThan(0);
          let elapsed = budget * 0.85;
          // Read-only clock presentation fixture; shared timing writes are not intercepted.
          await participantPage.route(interviewApi, async (route) => {
            const observedAt = new Date();
            await route.fulfill({
              json: {
                ...unchangedClock,
                timing: {
                  ...unchangedClock.timing,
                  observedAt: observedAt.toISOString(),
                  slices: [
                    {
                      ...currentTopic,
                      startedAt: new Date(observedAt.getTime() - elapsed).toISOString(),
                      endedAt: null,
                    },
                  ],
                },
              },
            });
          });
          await participantPage.reload();
          await expect(
            participantPage.getByText('Time is almost up', { exact: true }),
          ).toBeVisible();
          elapsed = budget;
          await participantPage.reload();
          await expect(
            participantPage.getByText('Time budget reached', { exact: true }),
          ).toBeVisible();
          await participantPage.unroute(interviewApi);
          await participantPage.reload();
        });
        await participantPage.getByRole('button', { name: 'Review my notes', exact: true }).click();
        await expect(
          participantPage.getByRole('textbox', { name: 'General notes', exact: true }),
        ).toHaveValue('Interviewer independent evidence');
        await expect
          .poll(() =>
            participantPage.evaluate(
              () => document.documentElement.scrollHeight <= window.innerHeight + 1,
            ),
          )
          .toBe(true);
        await participantPage
          .getByRole('button', { name: 'Back to interview', exact: true })
          .click();
        await test.step('Private assessment uses selected own sources and preserves human recommendations on desktop and mobile', async () => {
          await participantPage
            .getByRole('button', { name: 'Interview actions', exact: true })
            .click();
          await participantPage
            .getByRole('menuitem', { name: 'My assessment', exact: true })
            .click();
          await expect(participantPage.getByRole('main')).toHaveAttribute(
            'data-layout',
            'standard',
          );
          const reportUrl = participantPage.url();
          const reportApi = `${interviewApi}/report`;
          await participantPage
            .getByRole('combobox', { name: 'My overall recommendation', exact: true })
            .click();
          await participantPage.getByRole('option', { name: 'Strong Yes', exact: true }).click();
          await participantPage
            .getByRole('textbox', { name: 'Assessment summary', exact: true })
            .fill('My independent assessment summary');
          await participantPage
            .getByRole('textbox', { name: 'My impression notes', exact: true })
            .fill('Human impression kept separate');
          await expect
            .poll(
              async () =>
                (
                  await body<Schema['InterviewReportDetail']>(
                    await participantPage.request.get(reportApi),
                  )
                ).impressionComment,
            )
            .toBe('Human impression kept separate');
          await test.step('Failed background reads preserve dirty findings and updated source review can resume saving', async () => {
            const summary = participantPage.getByRole('textbox', {
              name: 'Assessment summary',
              exact: true,
            });
            await participantPage.route(reportApi, (route) =>
              route.fulfill({
                status: route.request().method() === 'GET' ? 503 : 409,
                json: { type: 'urn:umbrine:problem:hiring.conflict' },
              }),
            );
            try {
              await summary.fill('Unsaved findings retained during source review');
              await expect(
                participantPage.getByRole('button', { name: 'Retry saving', exact: true }),
              ).toBeVisible();
              // Refocusing triggers the same background query path as the periodic poll.
              await participantPage.evaluate(() =>
                window.dispatchEvent(new Event('visibilitychange')),
              );
              await expect(
                participantPage.getByRole('button', { name: 'Try again', exact: true }),
              ).toBeVisible();
              await expect(summary).toHaveValue('Unsaved findings retained during source review');
            } finally {
              await participantPage.unroute(reportApi);
            }
            const notes = await body<Schema['InterviewNotes']>(
              await participantPage.request.get(`${interviewApi}/notes`),
            );
            const participantSession = await body<{ csrfToken: string }>(
              await participantPage.request.get(`${hiringOrigin}/api/session`),
            );
            await body<Schema['InterviewNotes']>(
              await participantPage.request.put(`${interviewApi}/notes`, {
                headers: { 'X-CSRF-TOKEN': participantSession.csrfToken },
                data: {
                  expectedVersion: notes.version,
                  generalNotes: 'Interviewer independent evidence updated during assessment',
                  evidence: notes.evidence,
                },
              }),
            );
            await participantPage.getByRole('button', { name: 'Try again', exact: true }).click();
            const reviewSources = participantPage.getByRole('button', {
              name: 'Review updated source notes',
              exact: true,
            });
            await expect(reviewSources).toBeVisible();
            await expect(summary).toBeDisabled();
            await expect(summary).toHaveValue('Unsaved findings retained during source review');
            await expect(
              participantPage.getByRole('button', { name: 'Retry saving', exact: true }),
            ).toBeDisabled();
            await participantPage
              .getByRole('button', { name: 'My general notes', exact: true })
              .click();
            await expect(
              participantPage.getByText(
                'Interviewer independent evidence updated during assessment',
                {
                  exact: true,
                },
              ),
            ).toBeVisible();
            await reviewSources.click();
            await expect(summary).toBeEnabled();
            await participantPage
              .getByRole('button', { name: 'Retry saving', exact: true })
              .click();
            await expect
              .poll(
                async () =>
                  (
                    await body<Schema['InterviewReportDetail']>(
                      await participantPage.request.get(reportApi),
                    )
                  ).content.summary,
              )
              .toBe('Unsaved findings retained during source review');
          });
          await participantPage.reload();
          await expect(
            participantPage.getByRole('textbox', { name: 'Assessment summary', exact: true }),
          ).toHaveValue('Unsaved findings retained during source review');
          const ownReport = await body<Schema['InterviewReportDetail']>(
            await participantPage.request.get(reportApi),
          );
          expect(ownReport.notes.generalNotes).toBe(
            'Interviewer independent evidence updated during assessment',
          );
          const ownerReport = await body<Schema['InterviewReportDetail']>(
            await page.request.get(reportApi),
          );
          expect(ownerReport.content.summary).toBe('');
          expect(ownerReport.notes.generalNotes).toBe('Organizer private evidence');
          await participantPage
            .getByRole('cell', { name: ownReport.interview.criteria[0]!.content.name, exact: true })
            .click();
          await participantPage
            .getByRole('combobox', { name: 'Assessed level', exact: true })
            .click();
          await participantPage.getByRole('option', { name: 'None', exact: true }).click();
          await expect
            .poll(
              async () =>
                (
                  await body<Schema['InterviewReportDetail']>(
                    await participantPage.request.get(reportApi),
                  )
                ).content.findings[0]!.levelKey,
            )
            .toBe(
              ownReport.interview.criteria[0]!.content.levels.find(
                (level) => level.label === 'None',
              )!.key,
            );
          await participantPage
            .getByRole('combobox', { name: 'Assessed level', exact: true })
            .click();
          await participantPage.getByRole('option', { name: 'Unassessed', exact: true }).click();
          await participantPage
            .getByRole('textbox', { name: 'Supporting evidence', exact: true })
            .fill('Observed a concrete discussion example; limits remain.');
          await expect
            .poll(
              async () =>
                (
                  await body<Schema['InterviewReportDetail']>(
                    await participantPage.request.get(reportApi),
                  )
                ).content.findings[0]!.evidence,
            )
            .toContain('concrete discussion');
          await participantPage.setViewportSize({ width: 390, height: 844 });
          await expectNoHorizontalOverflow(participantPage);
          const findingPanel = participantPage.getByRole('dialog', {
            name: ownReport.interview.criteria[0]!.content.name,
            exact: true,
          });
          await expect(
            findingPanel.getByRole('textbox', { name: 'Supporting evidence', exact: true }),
          ).toHaveValue('Observed a concrete discussion example; limits remain.');
          await findingPanel.getByRole('button', { name: 'Close', exact: true }).click();
          await participantPage.getByRole('button', { name: 'Assistant', exact: true }).click();
          await participantPage.getByRole('button', { name: 'Draft with AI', exact: true }).click();
          await expect(
            participantPage.getByRole('button', { name: 'Apply proposal', exact: true }),
          ).toBeEnabled();
          await participantPage.screenshot({
            path: '.artifacts/hiring/preparation/private-assessment-mobile.png',
            fullPage: true,
          });
          await participantPage.reload();
          await participantPage.getByRole('button', { name: 'Assistant', exact: true }).click();
          await expect(
            participantPage.getByRole('button', { name: 'Apply proposal', exact: true }),
          ).toBeEnabled();
          const pendingReport = () =>
            participantPage.request
              .get(`${reportApi}/conversation`)
              .then(body<Schema['InterviewReportConversation']>);
          const beforeRefine = await pendingReport();
          const citedFinding = beforeRefine.proposal!.findings[0]!;
          expect(citedFinding.sourceKeys).toContain('general-notes');
          const reportScope = participantPage.getByRole('combobox', { name: 'Change scope' });
          const reportInstruction = participantPage.getByRole('textbox', {
            name: 'Instructions',
            exact: true,
          });
          const refineReport = participantPage.getByRole('button', {
            name: 'Refine proposal',
            exact: true,
          });
          await reportScope.click();
          await participantPage.getByRole('option', { name: 'Summary layout only' }).click();
          const layoutInstruction = 'Reformat the summary as a paragraph, preserving uncertainty.';
          await reportInstruction.fill(layoutInstruction);
          await refineReport.click();
          await expect(
            participantPage.getByText(/Choose Refine content and layout to reconcile them/),
          ).toBeVisible();
          await expect(reportInstruction).toHaveValue(layoutInstruction);
          expect(await pendingReport()).toEqual(beforeRefine);
          expect(
            (
              await body<Schema['InterviewReportDetail']>(
                await participantPage.request.get(reportApi),
              )
            ).content.findings[0],
          ).toMatchObject({
            levelKey: null,
            evidence: 'Observed a concrete discussion example; limits remain.',
            sourceKeys: [],
          });

          await test.step('A stale proposal retains the requested scope until the author chooses General', async () => {
            await expect(reportScope).toHaveValue('Summary layout only');
            const instruction = 'Use bullets in Summary only.';
            await reportInstruction.fill(instruction);
            const current = await body<Schema['InterviewReportDetail']>(
              await participantPage.request.get(reportApi),
            );
            const { csrfToken } = await body<Schema['SessionResponse']>(
              await participantPage.request.get(`${hiringOrigin}/api/session`),
            );
            const comment = 'Manual criterion uncertainty must remain outside the selected scope.';
            const saved = await body<Schema['InterviewReportDetail']>(
              await participantPage.request.put(reportApi, {
                headers: { 'X-CSRF-TOKEN': csrfToken },
                data: {
                  expectedVersion: current.version,
                  expectedSourceVersion: current.sourceVersion,
                  content: {
                    ...current.content,
                    findings: current.content.findings.map((finding) => ({ ...finding, comment })),
                  },
                  impressionComment: current.impressionComment,
                  overallRating: current.overallRating,
                  sources: current.sources,
                } satisfies Schema['SaveInterviewReport'],
              }),
            );
            expect(saved.content.findings[0]?.comment).toBe(comment);

            // Keep the composer mounted while the real query sees the other save.
            const refreshed = participantPage.waitForResponse(
              async (response) =>
                response.url() === reportApi &&
                response.request().method() === 'GET' &&
                response.ok() &&
                (await response.json()).version === saved.version,
            );
            await participantPage.evaluate(() =>
              window.dispatchEvent(new Event('visibilitychange')),
            );
            await refreshed;
            await expect(
              participantPage.getByText(/The draft or its saved sources have changed/),
            ).toBeVisible();
            await expect(reportScope).toHaveValue('Summary layout only');
            await expect(reportInstruction).toHaveValue(instruction);
            await expect(refineReport).toBeDisabled();
            await expect(
              participantPage.getByText(/Layout-only refinement needs a current proposal/),
            ).toBeVisible();

            const conversationsUrl = `${reportApi}/conversations`;
            const refineUrl = `${conversationsUrl}/${beforeRefine.id}/refine`;
            const sent: Array<{ url: string; body: unknown }> = [];
            participantPage.on('request', (request) => {
              if (request.method() === 'POST' && request.url().startsWith(conversationsUrl)) {
                sent.push({ url: request.url(), body: request.postDataJSON() });
              }
            });
            // Also exercise submission directly without the disabled button.
            await reportInstruction.evaluate((element) =>
              (element as HTMLTextAreaElement).form!.requestSubmit(),
            );
            expect(await pendingReport()).toMatchObject({
              id: beforeRefine.id,
              version: beforeRefine.version,
              proposal: beforeRefine.proposal,
              messages: beforeRefine.messages,
            });
            expect(sent).toEqual([]);

            await reportScope.click();
            await participantPage
              .getByRole('option', { name: 'Refine content and layout' })
              .click();
            await expect(reportScope).toHaveValue('Refine content and layout');
            await expect(reportInstruction).toHaveValue(instruction);
            await expect(refineReport).toBeEnabled();
            const recovered = participantPage.waitForResponse(
              (response) => response.url() === refineUrl && response.request().method() === 'POST',
            );
            await refineReport.click();
            expect((await recovered).ok()).toBe(true);
            expect(sent).toEqual([
              {
                url: refineUrl,
                body: {
                  expectedVersion: saved.version,
                  conversationVersion: beforeRefine.version,
                  instruction,
                  scope: 'General',
                },
              },
            ]);
            const stillSaved = await body<Schema['InterviewReportDetail']>(
              await participantPage.request.get(reportApi),
            );
            expect(stillSaved.version).toBe(saved.version);
            expect(stillSaved.content).toEqual(saved.content);
            expect(stillSaved.latestCompletion).toEqual(saved.latestCompletion);
          });
          await expect
            .poll(async () => (await pendingReport()).proposal?.summary)
            .toContain('Revised private summary');
          await expect(
            participantPage.getByRole('button', { name: 'Apply proposal', exact: true }),
          ).toBeEnabled();
          await participantPage
            .getByRole('button', { name: 'Apply proposal', exact: true })
            .click();
          await expect
            .poll(
              async () =>
                (
                  await body<Schema['InterviewReportDetail']>(
                    await participantPage.request.get(reportApi),
                  )
                ).content.summary,
            )
            .toContain('Revised private summary');
          await participantPage
            .getByRole('button', { name: 'My assessment draft', exact: true })
            .click();
          await expect(
            participantPage.getByRole('textbox', { name: 'My impression notes', exact: true }),
          ).toHaveValue('Human impression kept separate');
          await expect(
            participantPage.getByRole('combobox', {
              name: 'My overall recommendation',
              exact: true,
            }),
          ).toHaveValue('Strong Yes');
          expect(
            (
              await body<Schema['InterviewReportDetail']>(
                await participantPage.request.get(reportApi),
              )
            ).overallRating,
          ).toBe('StrongYes');
          expect(
            (
              await body<Schema['InterviewReportDetail']>(
                await participantPage.request.get(reportApi),
              )
            ).content.findings[0],
          ).toMatchObject({
            levelKey: null,
            evidence: citedFinding.evidence,
            sourceKeys: citedFinding.sourceKeys,
          });
          await participantPage.setViewportSize({ width: 1600, height: 1000 });
          await participantPage.screenshot({
            path: '.artifacts/hiring/preparation/private-assessment-desktop.png',
            fullPage: true,
          });
          await participantPage
            .getByRole('tab', { name: 'My assessment history', exact: true })
            .click();
          await expect(
            participantPage.getByText('Assessment proposal applied', { exact: true }).first(),
          ).toBeVisible();
          await participantPage.getByRole('tab', { name: 'Draft', exact: true }).click();
          await participantPage
            .getByRole('button', { name: 'Publish assessment', exact: true })
            .click();
          const completedResult = participantPage.getByRole('region', {
            name: 'Published assessment',
            exact: true,
          });
          await expect(completedResult).toBeVisible();
          await expect(completedResult).toContainText('Strong Yes');
          await expect(
            participantPage.getByRole('textbox', { name: 'Assessment summary', exact: true }),
          ).toHaveCount(0);
          const firstCompletion = (
            await body<Schema['InterviewReportDetail']>(
              await participantPage.request.get(reportApi),
            )
          ).latestCompletion!;
          const author = await body<Schema['SessionResponse']>(
            await participantPage.request.get(`${hiringOrigin}/api/session`),
          );
          await participantPage.context().grantPermissions(['clipboard-read', 'clipboard-write']);
          await completedResult
            .getByRole('button', { name: 'Copy assessment', exact: true })
            .click();
          const copied = await participantPage.evaluate(() => navigator.clipboard.readText());
          expect(copied).toContain('Strong Yes');
          expect(copied).toContain('Revised private summary');
          expect(copied).toContain(author.user.displayName);
          expect(copied).not.toContain('Human impression kept separate');
          // The organizer sees only the participant's published result, before publishing their own.
          const sharedEndpoint = `${reportApi}/published/${firstCompletion.id}`;
          const sharedReport = await body<Schema['InterviewPublishedReportDetail']>(
            await page.request.get(sharedEndpoint),
          );
          expect(sharedReport.authorId).toBe(author.user.id);
          expect(sharedReport.authorName).toBe(author.user.displayName);
          expect(sharedReport.content.summary).toContain('Revised private summary');
          expect(JSON.stringify(sharedReport)).not.toContain('Human impression kept separate');
          expect(sharedReport).not.toHaveProperty('sources');
          expect(sharedReport).not.toHaveProperty('methods');
          await page.goto(reportUrl);
          await page.getByRole('tab', { name: 'Published assessments', exact: true }).click();
          const publishedTable = page.getByRole('table', {
            name: 'Published assessments',
            exact: true,
          });
          await publishedTable
            .getByRole('button', {
              name: `${sharedReport.authorName} · Revision ${firstCompletion.revision}`,
              exact: true,
            })
            .click();
          const sharedResult = page
            .getByRole('dialog')
            .getByRole('region', { name: 'Published assessment', exact: true });
          await expect(sharedResult).toContainText('Revised private summary');
          await expect(sharedResult).toContainText('Strong Yes');
          await expect(
            sharedResult.getByText('Private preparation notes and evidence', { exact: true }),
          ).toHaveCount(0);
          await page.keyboard.press('Escape');
          await page.getByRole('link', { name: '← Interview workspace', exact: true }).click();
          await participantPage.setViewportSize({ width: 390, height: 844 });
          await expectNoHorizontalOverflow(participantPage);
          await participantPage.screenshot({
            path: '.artifacts/hiring/preparation/completed-assessment-mobile.png',
            fullPage: true,
          });
          await participantPage.reload();
          await expect(
            participantPage.getByRole('region', { name: 'Published assessment', exact: true }),
          ).toContainText('Strong Yes');
          await participantPage.setViewportSize({ width: 1600, height: 1000 });
          let releaseHistory!: () => void;
          const historyGate = new Promise<void>((resolve) => {
            releaseHistory = resolve;
          });
          const historyPattern = `${reportApi}/history**`;
          await participantPage.route(historyPattern, async (route) => {
            const response = await route.fetch();
            await historyGate;
            await route.fulfill({ response });
          });
          try {
            await participantPage
              .getByRole('button', { name: 'Start revision', exact: true })
              .click();
            await participantPage
              .getByRole('textbox', { name: 'Assessment summary', exact: true })
              .fill('Second assessment summary');
          } finally {
            releaseHistory();
            await participantPage.unroute(historyPattern);
          }
          await expect
            .poll(
              async () =>
                (
                  await body<Schema['InterviewReportDetail']>(
                    await participantPage.request.get(reportApi),
                  )
                ).content.summary,
            )
            .toBe('Second assessment summary');
          await participantPage
            .getByRole('combobox', { name: 'My overall recommendation', exact: true })
            .click();
          await participantPage.getByRole('option', { name: 'No', exact: true }).click();
          await participantPage
            .getByRole('button', { name: 'Publish assessment', exact: true })
            .click();
          await expect(
            participantPage.getByRole('region', { name: 'Published assessment', exact: true }),
          ).toContainText('Second assessment summary');
          await participantPage
            .getByRole('tab', { name: 'My assessment history', exact: true })
            .click();
          const versions = participantPage.getByRole('table', {
            name: 'My published versions',
            exact: true,
          });
          await expect(
            versions.getByRole('button', { name: 'Revision 2', exact: true }),
          ).toBeVisible();
          await versions.getByRole('button', { name: 'Revision 1', exact: true }).click();
          const earlier = participantPage
            .getByRole('dialog')
            .getByRole('region', { name: 'Published assessment', exact: true });
          await expect(earlier).toContainText('Strong Yes');
          await expect(earlier).toContainText('Revised private summary');
          await expect(earlier).not.toContainText('Second assessment summary');
          expect(firstCompletion.revision).toBe(1);
          await participantPage.screenshot({
            path: '.artifacts/hiring/preparation/completed-assessment-desktop.png',
            fullPage: true,
          });
          await participantPage.keyboard.press('Escape');
          expect(reportUrl).toContain('/report');
          await participantPage
            .getByRole('link', { name: '← Interview workspace', exact: true })
            .click();
        });
        await participantPage.getByRole('link', { name: 'Interviews', exact: true }).click();
        await expect(participantPage.getByRole('main')).toHaveAttribute('data-layout', 'standard');
        await participantPage
          .getByRole('link', { name: 'Prepared candidate', exact: true })
          .click();
        await expect(participantPage.getByRole('main')).toHaveAttribute('data-layout', 'workspace');
        await page.keyboard.press('Escape');
        await page.getByRole('button', { name: 'Finish interview', exact: true }).click();
        await expectScreen(
          page,
          /\/report$/,
          page.getByRole('textbox', { name: 'Assessment summary', exact: true }),
        );
        await expect(
          page.getByRole('textbox', { name: 'Assessment summary', exact: true }),
        ).toBeVisible();
        await page.getByRole('link', { name: '← Interview workspace', exact: true }).click();
        await expect(
          page.getByRole('region', { name: 'Interview clock', exact: true }),
        ).toContainText('Finished');
        const finishedTiming = await body<Schema['InterviewSessionDetail']>(
          await page.request.get(interviewApi),
        );
        await page.getByRole('button', { name: 'Continue interview', exact: true }).click();
        await expect
          .poll(
            async () =>
              (await body<Schema['InterviewSessionDetail']>(await page.request.get(interviewApi)))
                .timing.status,
          )
          .toBe(2);
        await expect(
          page.getByRole('button', { name: 'Review my notes', exact: true }),
        ).toBeVisible();
        const continuedTiming = await body<Schema['InterviewSessionDetail']>(
          await page.request.get(interviewApi),
        );
        expect(continuedTiming.timing.slices.slice(0, -1)).toEqual(finishedTiming.timing.slices);
        await page.getByRole('button', { name: 'Finish interview', exact: true }).click();
        await expectScreen(
          page,
          /\/report$/,
          page.getByRole('textbox', { name: 'Assessment summary', exact: true }),
        );
        await page.getByRole('link', { name: '← Interview workspace', exact: true }).click();
        await page.getByRole('button', { name: 'Interview actions', exact: true }).click();
        await page.getByRole('menuitem', { name: 'Participants & sharing', exact: true }).click();
        await participantRow.getByRole('button', { name: 'Revoke access', exact: true }).click();
        await expect(
          participantRow.getByRole('button', { name: 'Share interview', exact: true }),
        ).toBeVisible();
        expect((await participantPage.request.get(`${interviewApi}/notes`)).status()).toBe(404);
        await participantPage.reload();
        await expect(
          participantPage.getByText(
            'This interview is unavailable or has not been shared with you.',
            { exact: true },
          ),
        ).toBeVisible();
      } finally {
        await participant.close();
      }
    } finally {
      await context.close();
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
});
