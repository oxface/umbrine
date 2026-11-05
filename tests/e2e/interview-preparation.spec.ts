import { expect, test, type APIResponse } from '@playwright/test';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { copyFile, chmod, mkdir, readFile, rm } from 'node:fs/promises';
import { resolve, join } from 'node:path';
import { organizationOrigin, personnelOrigin, hiringOrigin } from './environment';
import type { components } from '../../packages/api-client/src/generated/api';
type Schema = components['schemas'];
const execute = promisify(execFile);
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
      const root = `${hiringOrigin}/api/organizations/${organizationSlug}`;
      const prefix = `${root}/hiring`;
      const session = await body<{ csrfToken: string }>(
        await page.request.get(`${hiringOrigin}/api/session`),
      );
      const headers = { 'X-CSRF-TOKEN': session.csrfToken };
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
                  key: 'tech',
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
      await tech.getByRole('checkbox', { name: 'Preparation interviewer', exact: false }).check();
      await tech.getByRole('combobox', { name: 'Select material for', exact: true }).click();
      await page.getByRole('option', { name: 'Preparation interviewer', exact: true }).click();
      await tech.getByRole('button', { name: 'Add material', exact: true }).click();
      const picker = page.getByRole('dialog', { name: 'Add material', exact: true });
      await picker
        .getByRole('textbox', { name: 'Find eligible questions or exercises', exact: true })
        .fill('Idempotency');
      await picker.getByRole('button', { name: 'Add material', exact: true }).click();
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
      await page.getByRole('tab', { name: 'History', exact: true }).click();
      await expect(
        page.getByRole('heading', { name: 'Interview preparation saved', exact: true }),
      ).toBeVisible();
      await expect(page.getByRole('region', { name: 'History', exact: true })).toContainText(
        'Preparation interviewer',
      );
      await page.getByRole('tab', { name: 'Interview preparation', exact: true }).click();
      await page.screenshot({ path: '.artifacts/hiring/preparation/desktop.png', fullPage: true });
      await page.setViewportSize({ width: 390, height: 844 });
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
