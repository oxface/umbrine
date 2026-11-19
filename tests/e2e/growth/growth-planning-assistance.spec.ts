import { transitionTimeout } from '../timeouts';
import { newAppContext, test, expect, type APIResponse, type Locator } from '../fixtures';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { readFile, rm } from 'node:fs/promises';
import { join, resolve } from 'node:path';
import { growthOrigin, organizationOrigin, personnelOrigin, hiringOrigin } from '../environment';
import { expectNoHorizontalOverflow } from '../layout';
import { fundOrganization } from '../workforce';
import type { components } from '../../../packages/api-client/src/generated/api';
const execute = promisify(execFile);
type Schema = components['schemas'];
async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}
async function generate(panel: Locator, instruction: string) {
  await panel.getByRole('textbox', { name: 'Instructions', exact: true }).fill(instruction);
  await panel.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(panel.getByRole('button', { name: 'Apply proposal', exact: true })).toBeVisible();
}

test('Planning assistants keep baseline suggestions provisional, selectively add objectives and save unpublished skill drafts @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(240_000);
  const directory = resolve('.artifacts/browser-review', `growth-planning-${Date.now()}`);
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Growth planning ${Date.now()}`,
        UMBRINE_REVIEW_ORGANIZATION_ORIGIN: organizationOrigin,
        UMBRINE_REVIEW_PERSONNEL_ORIGIN: personnelOrigin,
        UMBRINE_REVIEW_HIRING_ORIGIN: hiringOrigin,
        UMBRINE_REVIEW_GROWTH_ORIGIN: growthOrigin,
        UMBRINE_REVIEW_IDENTITY_ORIGIN: process.env.UMBRINE_E2E_IDENTITY_ORIGIN,
      },
    });
    const ready = JSON.parse(await readFile(join(directory, 'ready.json'), 'utf8')) as {
      organizationSlug: string;
      sessions: Record<string, { path: string }>;
    };
    await fundOrganization(browser, ready.organizationSlug);
    const context = await newAppContext(browser, {
      storageState: ready.sessions.maintainer.path,
      ignoreHTTPSErrors: true,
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
              name: 'Rollback practice',
              description: 'Explain and demonstrate rollback.',
              sourceText: '',
              levels: [
                {
                  key: 'basic',
                  label: 'Basic',
                  description: 'Rollback safely.',
                  points: [
                    {
                      key: 'theory',
                      description: 'Explain a safe rollback plan.',
                      requiredXp: null,
                    },
                    {
                      key: 'practice',
                      description: 'Retain output from a practical rollback.',
                      requiredXp: 1,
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
              name: 'Planning target',
              description: '',
              sourceText: '',
              requirements: [{ skillSlug: skill.slug, revision: 1, levelKey: 'basic' }],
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
      let roadmap = await body<Schema['RoadmapDetail']>(
        await context.request.post(api + '/me/roadmap', { headers }),
      );
      roadmap = await body<Schema['RoadmapDetail']>(
        await context.request.put(`${api}/me/roadmaps/${roadmap.id}`, {
          headers,
          data: {
            expectedVersion: roadmap.version,
            title: 'Next development period',
            content: { ...roadmap.content, targetProfile: { slug: profile.slug, revision: 1 } },
          },
        }),
      );
      const page = await context.newPage();
      page.setDefaultTimeout(transitionTimeout);
      await page.goto(growthOrigin + root + '/roadmap');
      await page.getByRole('tab', { name: 'Starting levels', exact: false }).click();
      await page.getByRole('button', { name: 'Draft starting levels', exact: true }).click();
      let panel = page.getByRole('dialog', { name: 'Draft starting levels', exact: true });
      await generate(panel, 'Previous assessment: Basic yesterday. Help retain the source.');
      await expect(
        panel.getByRole('button', { name: 'Apply proposal', exact: true }),
      ).toBeDisabled();
      await panel.getByRole('checkbox', { name: 'Use this starting level', exact: true }).check();
      await panel.getByRole('button', { name: 'Apply proposal', exact: true }).click();
      await expect(panel.getByRole('button', { name: 'Apply proposal', exact: true })).toHaveCount(
        0,
      );
      await panel.getByRole('button', { name: 'Close', exact: true }).click();
      await expect(
        page.getByText('Provisional · self-reported', { exact: true }).first(),
      ).toBeVisible();
      await page.getByRole('tab', { name: 'Overview', exact: true }).click();
      await page
        .getByRole('checkbox', { name: 'Select all skills for planning', exact: true })
        .check();
      await page.getByRole('button', { name: 'Plan objectives', exact: true }).click();
      panel = page.getByRole('dialog', { name: 'Plan objectives', exact: true });
      await generate(panel, 'Plan useful theory and practical exercises for this period.');
      await expect(
        panel.getByRole('checkbox', { name: 'Add this objective', exact: true }),
      ).toHaveCount(2);
      await panel.getByRole('checkbox', { name: 'Add this objective', exact: true }).last().check();
      await panel.getByRole('button', { name: 'Apply proposal', exact: true }).click();
      await expect(panel.getByRole('button', { name: 'Apply proposal', exact: true })).toHaveCount(
        0,
      );
      await panel.getByRole('button', { name: 'Close', exact: true }).click();
      const objectives = await body<{
        items: Schema['RoadmapObjectiveSummary'][];
        totalCount: number;
      }>(await context.request.get(`${api}/me/roadmap/objectives?roadmapId=${roadmap.id}`));
      expect(objectives.totalCount).toBe(1);
      expect(objectives.items[0].title).toBe('Practice 2');
      expect(objectives.items[0].state).toBe('planned');
      await page.setViewportSize({ width: 390, height: 844 });
      await page.getByRole('tab', { name: 'Objectives', exact: true }).click();
      await expect(page.getByText('Practice 2', { exact: true }).first()).toBeVisible();
      await expectNoHorizontalOverflow(page);
      await page.screenshot({
        path: info.outputPath('growth-planning-mobile.png'),
        fullPage: true,
      });
      await body(
        await context.request.post(`${api}/skills/${skill.slug}/revise`, {
          headers,
          data: { expectedVersion: skill.version },
        }),
      );
      await page.goto(growthOrigin + root + `/skills/${skill.slug}`);
      await page.getByRole('button', { name: 'Draft with assistant', exact: true }).click();
      panel = page.getByRole('dialog', { name: 'Draft with assistant', exact: true });
      await generate(panel, 'Clarify the description; preserve the scale and rubric points.');
      await expectNoHorizontalOverflow(page);
      await panel.getByRole('button', { name: 'Apply proposal', exact: true }).click();
      await expect(panel.getByRole('button', { name: 'Apply proposal', exact: true })).toHaveCount(
        0,
      );
      const revised = await body<Schema['SkillDetail']>(
        await context.request.get(`${api}/skills/${skill.slug}`),
      );
      expect(revised.published?.number).toBe(1);
      expect(revised.draft?.number).toBe(2);
      expect(revised.draft?.content.levels[0].points).toHaveLength(2);
    } finally {
      await context.close();
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
});
