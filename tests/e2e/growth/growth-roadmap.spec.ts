import { transitionTimeout } from '../timeouts';
import { newAppContext, test, expect, type APIResponse } from '../fixtures';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import {
  browserFixtureDirectory,
  growthOrigin,
  organizationOrigin,
  personnelOrigin,
  hiringOrigin,
} from '../environment';
import { expectNoHorizontalOverflow } from '../layout';
import type { components } from '../../../packages/api-client/src/generated/api';
const execute = promisify(execFile);
type Schema = components['schemas'];
async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

test('Personal roadmap keeps provisional sources, pinned skill work and retained self-completion evidence private to the linked person @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(240000);
  const stamp = Date.now();
  const directory = browserFixtureDirectory('roadmap', stamp);
  const env = {
    ...process.env,
    UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
    UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
    UMBRINE_REVIEW_ORGANIZATION_NAME: `Personal roadmap ${stamp}`,
    UMBRINE_REVIEW_ORGANIZATION_ORIGIN: organizationOrigin,
    UMBRINE_REVIEW_PERSONNEL_ORIGIN: personnelOrigin,
    UMBRINE_REVIEW_HIRING_ORIGIN: hiringOrigin,
    UMBRINE_REVIEW_GROWTH_ORIGIN: growthOrigin,
    UMBRINE_REVIEW_IDENTITY_ORIGIN: process.env.UMBRINE_E2E_IDENTITY_ORIGIN,
  };
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], { env });
    const ready = JSON.parse(await readFile(join(directory, 'ready.json'), 'utf8')) as {
      organizationSlug: string;
      sessions: Record<string, { path: string }>;
    };
    const context = await newAppContext(browser, {
      storageState: ready.sessions.maintainer.path,

      viewport: { width: 1440, height: 1000 },
    });
    try {
      const root = `/organizations/${ready.organizationSlug}`;
      const api = `${growthOrigin}/api${root}/growth`;
      const session = await body<{ csrfToken: string }>(
        await context.request.get(growthOrigin + '/api/session'),
      );
      const headers = { 'X-CSRF-TOKEN': session.csrfToken };
      let skill = await body<Schema['SkillDetail']>(
        await context.request.post(api + '/skills', { headers }),
      );
      skill = await body<Schema['SkillDetail']>(
        await context.request.put(`${api}/skills/${skill.slug}/draft`, {
          headers,
          data: {
            expectedVersion: skill.version,
            content: {
              name: 'Deployment rollback',
              description: 'Prepare, perform and verify safe rollbacks.',
              sourceText: 'Exact original rollback expectations.',
              levels: [
                {
                  key: 'basic',
                  label: 'Basic',
                  description: 'Explain rollback preparation.',
                  points: [
                    {
                      key: 'theory',
                      description: 'Explain a verified rollback plan.',
                      requiredXp: null,
                    },
                  ],
                },
                {
                  key: 'expert',
                  label: 'Expert',
                  description: 'Lead production rollback exercises.',
                  points: [
                    {
                      key: 'practical',
                      description: 'Demonstrate a tested production rollback.',
                      requiredXp: 2,
                    },
                  ],
                },
              ],
            },
          },
        }),
      );
      skill = await body<Schema['SkillDetail']>(
        await context.request.post(`${api}/skills/${skill.slug}/publish`, {
          headers,
          data: { expectedVersion: skill.version },
        }),
      );
      let profile = await body<Schema['TargetProfileDetail']>(
        await context.request.post(api + '/target-profiles', { headers }),
      );
      profile = await body<Schema['TargetProfileDetail']>(
        await context.request.put(`${api}/target-profiles/${profile.slug}/draft`, {
          headers,
          data: {
            expectedVersion: profile.version,
            content: {
              name: 'Senior Backend Engineer',
              description: '',
              sourceText: '',
              requirements: [{ skillSlug: skill.slug, revision: 1, levelKey: 'expert' }],
            },
          },
        }),
      );
      await body(
        await context.request.post(`${api}/target-profiles/${profile.slug}/publish`, {
          headers,
          data: { expectedVersion: profile.version },
        }),
      );
      const page = await context.newPage();
      page.setDefaultTimeout(transitionTimeout);
      await page.goto(growthOrigin + root + '/roadmap');
      await page.getByRole('button', { name: 'Start roadmap', exact: true }).click();
      await page
        .getByRole('combobox', { name: 'Target job profile', exact: true })
        .fill('Senior Backend');
      await page.getByRole('option', { name: 'Senior Backend Engineer · 1', exact: true }).click();
      await expect(
        page.getByText('Starting level not recorded', { exact: true }).first(),
      ).toBeVisible();
      const targetInput = page.getByRole('combobox', { name: 'Target job profile', exact: true });
      await targetInput.fill('No matching profile');
      await expect(page.getByText('No matching options.', { exact: true })).toBeVisible();
      await targetInput.press('Escape');
      await expect(targetInput).toHaveValue('Senior Backend Engineer · 1');
      await expect(page.locator('[data-slot=combobox-content]')).toBeHidden();
      await page.getByRole('tab', { name: 'Plan', exact: true }).click();
      await expect(page.getByRole('tab', { name: 'Plan', exact: true })).toHaveAttribute(
        'aria-selected',
        'true',
      );
      await page
        .getByLabel('Development focus starts (optional)', { exact: true })
        .fill('2026-11-01');
      await page
        .getByLabel('Development focus ends (optional)', { exact: true })
        .fill('2027-01-31');
      await page
        .getByLabel('Planning notes', { exact: true })
        .fill('Focus on verifiable rollback practice.');
      await page.getByRole('tab', { name: 'Starting levels', exact: true }).click();
      await page.getByRole('button', { name: 'Add level', exact: true }).click();
      await page.getByRole('combobox', { name: 'Choose a skill', exact: true }).fill('Deployment');
      await page.getByRole('option', { name: 'Deployment rollback', exact: true }).click();
      await page.getByRole('combobox', { name: 'Choose a proficiency level', exact: true }).click();
      await page.getByRole('option', { name: 'Basic', exact: true }).click();
      await page.getByRole('button', { name: 'Use this skill level', exact: true }).click();
      await page.getByLabel('Previous assessment date', { exact: true }).fill('2026-01-05');
      await page
        .getByLabel('Assessment source', { exact: true })
        .fill('Previous company PPR, signed summary.');
      await page
        .getByLabel('Source details and qualifications', { exact: true })
        .fill('Individual point findings were not recorded.');
      await page.keyboard.press('Escape');
      await expect(
        page.getByRole('alertdialog', { name: 'Leave with unsaved changes?' }),
      ).toBeVisible();
      await page.getByRole('button', { name: 'Stay on this page', exact: true }).click();
      await expect(page.getByLabel('Assessment source', { exact: true })).toHaveValue(
        'Previous company PPR, signed summary.',
      );
      await page.getByRole('button', { name: 'Record level', exact: true }).click();
      const startingLevels = page.getByRole('table', { name: 'Starting levels', exact: true });
      await expect(
        startingLevels.getByText('Provisional · self-reported', { exact: true }),
      ).toBeVisible();
      await expect(startingLevels.getByText('Self-reported:', { exact: true })).toBeVisible();
      await expect(startingLevels.getByText('Previous company PPR, signed summary.')).toBeVisible();
      await expect
        .poll(
          async () =>
            (
              await body<Schema['MyRoadmapWorkspace']>(
                await context.request.get(api + '/me/roadmap'),
              )
            ).roadmap!.content.baselines.length,
        )
        .toBe(1);
      await page.getByRole('tab', { name: 'Overview', exact: true }).click();
      await expect(
        page
          .getByRole('table', { name: 'Planning gaps', exact: true })
          .getByText('Below target · level gap: 1', { exact: true }),
      ).toBeVisible();
      await page.getByRole('tab', { name: 'Objectives', exact: true }).click();
      await page.getByRole('button', { name: 'New objective', exact: true }).click();
      const panel = page.getByRole('dialog');
      const detailsTab = panel.getByRole('tab', { name: 'Details', exact: true });
      expect(
        await detailsTab.evaluate((element) => element.getBoundingClientRect().height),
      ).toBeGreaterThanOrEqual(40);
      expect(
        await detailsTab.evaluate((element) =>
          Math.abs(
            element.parentElement!.getBoundingClientRect().bottom -
              element.getBoundingClientRect().bottom,
          ),
        ),
      ).toBeLessThanOrEqual(1);
      expect(
        await detailsTab.evaluate((element) => getComputedStyle(element, '::after').bottom),
      ).toBe('0px');
      expect(
        await detailsTab.evaluate((element) => parseFloat(getComputedStyle(element).paddingLeft)),
      ).toBeGreaterThanOrEqual(12);

      await page
        .getByLabel('Objective title', { exact: true })
        .fill('Practice and document a production rollback');
      await page
        .getByLabel('Planned activities', { exact: true })
        .fill('Prepare the runbook, test a rollback and review the result.');
      await page
        .getByLabel('Expected evidence', { exact: true })
        .fill('A supplied runbook and dated verification notes.');
      await page.getByLabel('Deadline (optional)', { exact: true }).fill('2027-01-15');
      await panel.getByRole('tab', { name: 'Requirements', exact: true }).click();
      await page.getByRole('combobox', { name: 'Choose a skill', exact: true }).click();
      await page.getByRole('option', { name: 'Deployment rollback', exact: true }).click();
      await page.getByRole('combobox', { name: 'Choose a proficiency level', exact: true }).click();
      await page.getByRole('option', { name: 'Expert', exact: true }).click();
      await page.getByRole('combobox', { name: 'Rubric requirement', exact: true }).click();
      await page
        .getByRole('option', { name: 'Demonstrate a tested production rollback.', exact: true })
        .click();
      await page.getByRole('button', { name: 'Link requirement', exact: true }).click();
      await panel.getByRole('tab', { name: 'Progress', exact: true }).click();
      await page.getByRole('button', { name: 'Add progress entry', exact: true }).click();
      const originalNotes = 'My rollback notes\nFollowed the runbook.';
      await page.getByLabel('Progress notes', { exact: true }).fill(originalNotes);
      await page.getByRole('button', { name: 'Add evidence', exact: true }).click();
      await page.getByLabel('Evidence label', { exact: true }).fill('Rollback runbook');
      await page
        .getByLabel('External reference URL (optional)', { exact: true })
        .fill('https://example.test/runbook');
      await page
        .getByLabel('Supplied evidence text', { exact: true })
        .fill('Verified service recovery and rollback logs.');
      await expect(page.getByRole('button', { name: 'Start work', exact: true })).toBeEnabled();
      await page.getByRole('button', { name: 'Start work', exact: true }).click();
      await expect(panel.getByText('In progress', { exact: true })).toBeVisible();
      await page
        .getByLabel('What did you accomplish?', { exact: true })
        .fill('I completed the planned exercise. This has not been independently assessed.');
      await panel.getByRole('button', { name: 'Close', exact: true }).click();
      await expect(
        page.getByRole('alertdialog', { name: 'Leave with unsaved changes?' }),
      ).toBeVisible();
      await page.getByRole('button', { name: 'Stay on this page', exact: true }).click();
      await expect(panel).toBeVisible();
      await expect(page.getByLabel('What did you accomplish?', { exact: true })).toHaveValue(
        'I completed the planned exercise. This has not been independently assessed.',
      );
      await page.getByRole('button', { name: 'Mark self-completed', exact: true }).click();
      await expect(panel.getByText('Self-completed · unconfirmed', { exact: true })).toBeVisible();
      await panel.getByRole('tab', { name: 'Details', exact: true }).click();
      await expect(panel.getByRole('tab', { name: 'Details', exact: true })).toHaveAttribute(
        'aria-selected',
        'true',
      );
      await expect(panel.getByRole('tabpanel', { name: 'Details', exact: true })).toBeVisible();
      await expect(panel.getByRole('tabpanel', { name: 'Progress', exact: true })).toBeHidden();
      await expect(page.getByLabel('Objective title', { exact: true })).toBeDisabled();
      const objectiveSlug = new URL(page.url()).searchParams.get('objective')!;
      const completed = await body<Schema['RoadmapObjectiveDetail']>(
        await context.request.get(`${api}/me/roadmap/objectives/${objectiveSlug}`),
      );
      expect(completed.content.progress[0].notes).toBe(originalNotes);
      expect(completed.content.requirements[0].revision).toBe(1);
      await expectNoHorizontalOverflow(page);
      await page.screenshot({
        path: info.outputPath('roadmap-objective-desktop.png'),
        fullPage: true,
      });
      await page.emulateMedia({ colorScheme: 'dark' });
      await expect(page.locator('body')).toHaveCSS('background-color', 'rgb(12, 21, 41)');
      await page.screenshot({
        path: info.outputPath('roadmap-objective-desktop-dark.png'),
        fullPage: true,
      });
      await page.emulateMedia({ colorScheme: 'light' });
      await expect(page.locator('body')).toHaveCSS('background-color', 'rgb(241, 245, 252)');
      skill = await body<Schema['SkillDetail']>(
        await context.request.post(`${api}/skills/${skill.slug}/revise`, {
          headers,
          data: { expectedVersion: skill.version },
        }),
      );
      skill = await body<Schema['SkillDetail']>(
        await context.request.put(`${api}/skills/${skill.slug}/draft`, {
          headers,
          data: {
            expectedVersion: skill.version,
            content: { ...skill.draft!.content, name: 'New rollback expectations' },
          },
        }),
      );
      await body(
        await context.request.post(`${api}/skills/${skill.slug}/publish`, {
          headers,
          data: { expectedVersion: skill.version },
        }),
      );
      await page.reload();
      await panel.getByRole('tab', { name: 'Requirements', exact: true }).click();
      await expect(
        page.getByText(
          'Deployment rollback · revision 1 · Expert · Demonstrate a tested production rollback.',
          { exact: true },
        ),
      ).toBeVisible();
      await panel.getByRole('tab', { name: 'Progress', exact: true }).click();
      await page.getByRole('button', { name: 'Reopen', exact: true }).click();
      await page.getByLabel('Progress notes', { exact: true }).fill('Corrected later notes.');
      await expect
        .poll(
          async () =>
            (
              await body<Schema['RoadmapObjectiveDetail']>(
                await context.request.get(`${api}/me/roadmap/objectives/${objectiveSlug}`),
              )
            ).content.progress[0].notes,
        )
        .toBe('Corrected later notes.');
      await panel.getByRole('tab', { name: 'Change history', exact: true }).click();
      await panel.locator('summary').filter({ hasText: 'Retained changes' }).click();
      // Change history rows are summaries; expanding one reads its retained snapshot.
      const snapshotRead = page.waitForResponse(
        (response) =>
          /\/history\/[0-9a-f-]{36}$/.test(new URL(response.url()).pathname) && response.ok(),
      );
      await page
        .locator('summary')
        .filter({ hasText: 'Self-reported completion recorded' })
        .click();
      await snapshotRead;
      await expect(
        page.getByText('My rollback notes Followed the runbook.', { exact: true }),
      ).toBeVisible();
      await page.setViewportSize({ width: 390, height: 844 });
      await expectNoHorizontalOverflow(page);
      await page.screenshot({
        path: info.outputPath('roadmap-history-mobile.png'),
        fullPage: true,
      });
      for (const role of ['reader', 'outsider']) {
        const viewer = await newAppContext(browser, {
          storageState: ready.sessions[role].path,
        });
        try {
          expect(
            (await viewer.request.get(`${api}/me/roadmap/objectives/${objectiveSlug}`)).status(),
          ).toBe(403);
          expect((await viewer.request.get(`${api}/me/roadmap/history`)).status()).toBe(403);
        } finally {
          await viewer.close();
        }
      }
      await panel.getByRole('button', { name: 'Close', exact: true }).click();
      await expect(panel).toHaveCount(0);
      await page.getByRole('combobox', { name: 'Filter by skill', exact: true }).click();
      await page.getByRole('option', { name: 'New rollback expectations', exact: true }).click();
      await expect(
        page.getByRole('link', {
          name: 'Practice and document a production rollback',
          exact: true,
        }),
      ).toBeVisible();
      await page.getByRole('button', { name: 'Table', exact: true }).click();
      await page
        .getByRole('link', { name: 'Practice and document a production rollback', exact: true })
        .click();
      await expect(panel.getByLabel('Objective title', { exact: true })).toHaveValue(
        'Practice and document a production rollback',
      );
      await panel.getByRole('button', { name: 'Close', exact: true }).click();
      await expect(panel).toHaveCount(0);
      await page.goBack();
      await expect(panel).toBeVisible();
      await page.goForward();
      await expect(panel).toHaveCount(0);
      await page.getByRole('button', { name: 'Cards', exact: true }).click();
      const saved = (
        await body<Schema['MyRoadmapWorkspace']>(await context.request.get(api + '/me/roadmap'))
      ).roadmap!;
      expect(saved.content.targetProfile!.revision).toBe(1);
      expect(saved.content.baselines[0].revision).toBe(1);
      await expectNoHorizontalOverflow(page);
      await page.screenshot({
        path: info.outputPath('roadmap-overview-mobile.png'),
        fullPage: true,
      });
      await page.getByRole('tab', { name: 'Plan', exact: true }).click();
      await page.getByLabel('Roadmap title', { exact: true }).fill('2026 rollback development');
      await expect
        .poll(
          async () =>
            (
              await body<Schema['MyRoadmapWorkspace']>(
                await context.request.get(`${api}/me/roadmaps/${saved.id}`),
              )
            ).roadmap!.title,
        )
        .toBe('2026 rollback development');
      await page.getByRole('link', { name: 'Active roadmap', exact: true }).click();
      await expect(
        page.getByRole('heading', { name: '2026 rollback development', exact: true }),
      ).toBeVisible();
      await page.getByRole('tab', { name: 'Plan', exact: true }).click();
      await expect(
        page.getByRole('button', { name: 'Archive roadmap', exact: true }),
      ).toBeEnabled();
      await page.getByRole('button', { name: 'Archive roadmap', exact: true }).click();
      await page
        .getByRole('alertdialog')
        .getByRole('button', { name: 'Archive roadmap', exact: true })
        .click();
      await expect(page.getByRole('alertdialog')).toHaveCount(0);
      await expect(page.getByText('This roadmap is closed.', { exact: false })).toBeVisible();
      await expect(page.getByLabel('Roadmap title', { exact: true })).toHaveCount(0);
      await page.getByRole('link', { name: 'Active roadmap', exact: true }).click();
      await page.getByRole('button', { name: 'Start roadmap', exact: true }).click();
      await expect(page.getByRole('tab', { name: 'Overview', exact: true })).toBeVisible();
      const next = (
        await body<Schema['MyRoadmapWorkspace']>(await context.request.get(`${api}/me/roadmap`))
      ).roadmap!;
      expect(next.id).not.toBe(saved.id);
      expect(next.content.baselines).toHaveLength(0);
      expect(next.content.targetProfile).toBeNull();
      await page.getByRole('link', { name: 'Roadmap history', exact: true }).click();
      await expect(
        page.getByRole('link', { name: '2026 rollback development', exact: true }),
      ).toBeVisible();
      await expectNoHorizontalOverflow(page);
      await page.screenshot({ path: info.outputPath('roadmap-list-mobile.png'), fullPage: true });
      await page.setViewportSize({ width: 1440, height: 1000 });
      await page.screenshot({ path: info.outputPath('roadmap-list-desktop.png'), fullPage: true });
      await page.getByRole('link', { name: '2026 rollback development', exact: true }).click();
      await page.reload();
      await expect(
        page.getByRole('heading', { name: '2026 rollback development', exact: true }),
      ).toBeVisible();
      await expect(page.getByText('This roadmap is closed.', { exact: false })).toBeVisible();
      await page.getByRole('tab', { name: 'Objectives', exact: true }).click();
      await expect(page.getByRole('button', { name: 'New objective', exact: true })).toHaveCount(0);
      await page
        .getByRole('link', { name: 'Practice and document a production rollback', exact: true })
        .click();
      await expect(panel).toBeVisible();
      await expect(panel.getByLabel('Objective title', { exact: true })).toHaveCount(0);
      await panel.getByRole('tab', { name: 'Progress', exact: true }).click();
      await expect(panel.getByText('Corrected later notes.', { exact: true })).toBeVisible();
      await expectNoHorizontalOverflow(page);
      await page.screenshot({
        path: info.outputPath('closed-roadmap-objective-desktop.png'),
        fullPage: true,
      });
      await page.setViewportSize({ width: 390, height: 844 });
      await expectNoHorizontalOverflow(page);
      await page.screenshot({
        path: info.outputPath('closed-roadmap-objective-mobile.png'),
        fullPage: true,
      });
      await panel.getByRole('button', { name: 'Close', exact: true }).click();
      await page.getByRole('link', { name: 'Active roadmap', exact: true }).click();
      await expect(
        page.getByRole('heading', { name: 'Untitled roadmap', exact: true }),
      ).toBeVisible();
      expect(new URL(page.url()).searchParams.get('roadmap')).toBe(next.id);
    } finally {
      await context.close();
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
});
