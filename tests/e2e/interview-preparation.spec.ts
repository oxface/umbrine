import { expect, test, type APIResponse } from '@playwright/test';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { copyFile, chmod, mkdir, readFile, rm } from 'node:fs/promises';
import { resolve, join } from 'node:path';
import { organizationOrigin, personnelOrigin, hiringOrigin } from './environment';
import { fundOrganization } from './workforce';
import type { components } from '../../packages/api-client/src/generated/api';
type Schema = components['schemas'];
const execute = promisify(execFile);
test.use({ actionTimeout: 15000 });
async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}
test('Candidate interview preparation selects named people and published material, preserves history and works on mobile', async ({
  browser,
}) => {
  test.setTimeout(240000);
  const directory = resolve('.artifacts/browser-review', `preparation-${Date.now()}`);
  await mkdir('.artifacts/hiring/preparation', { recursive: true });
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_ORGANIZATION_ORIGIN: organizationOrigin,
        UMBRINE_REVIEW_PERSONNEL_ORIGIN: personnelOrigin,
        UMBRINE_REVIEW_HIRING_ORIGIN: hiringOrigin,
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
    const context = await browser.newContext({
      storageState: ready.sessions.owner!.path,
      ignoreHTTPSErrors: true,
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
      await expect(tech).toContainText('16 min not yet covered');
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
          name: 'Use preparation settings in a new conversation',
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
      await page
        .getByRole('button', { name: 'Use current blueprint and review selections', exact: true })
        .click();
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
      expect(
        await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth),
      ).toBe(true);
      await page.getByRole('tab', { name: 'Candidate brief', exact: true }).click();
      await screening.screenshot({ path: '.artifacts/hiring/preparation/screening-mobile.png' });
      expect(
        await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth),
      ).toBe(true);
      const reader = await browser.newContext({
        storageState: ready.sessions.reader!.path,
        ignoreHTTPSErrors: true,
      });
      try {
        expect((await reader.request.get(preparationUrl)).status()).toBe(404);
      } finally {
        await reader.close();
      }
    } finally {
      await context.close();
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
});
