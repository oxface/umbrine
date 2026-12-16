import { transitionTimeout } from '../timeouts';
import { expectAddress, expectScreen, openPopup, chooseOption } from '../readiness';
import { newAppContext, expect, test, type APIResponse } from '../fixtures';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import {
  browserFixtureDirectory,
  organizationOrigin,
  personnelOrigin,
  hiringOrigin,
  growthOrigin,
  helpOrigin,
} from '../environment';
import { expectNoHorizontalOverflow } from '../layout';
import type { components } from '../../../packages/api-client/src/generated/api';
const execute = promisify(execFile);
type Schema = components['schemas'];
async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

test('Growth framework shares authoring tables and forms, preserves pinned revisions and manages skill lifecycle @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(300000);
  const stamp = Date.now();
  const directory = browserFixtureDirectory('growth', stamp);
  const env = {
    ...process.env,
    UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
    UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
    UMBRINE_REVIEW_ORGANIZATION_NAME: `Growth verification ${stamp}`,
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
      const page = await context.newPage();
      page.setDefaultTimeout(transitionTimeout);
      const root = `/organizations/${ready.organizationSlug}`;
      const prefix = `/api${root}/growth`;
      await page.goto(growthOrigin + root + '/tags');
      const [guide] = await Promise.all([
        context.waitForEvent('page'),
        page
          .getByRole('link', { name: 'Help with Skill tags (opens in a new tab)', exact: true })
          .click(),
      ]);
      await expectScreen(
        guide,
        helpOrigin + '/growth/framework#help-tags',
        guide.locator('#help-tags'),
      );
      await expect(guide.locator('#help-tags')).toBeInViewport();
      await expectAddress(page, growthOrigin + root + '/tags');
      await guide.close();
      await page.getByRole('button', { name: 'New tag', exact: true }).click();
      await page.getByLabel('Tag name', { exact: true }).fill('Hard');
      await page.getByLabel('Group (optional)', { exact: true }).fill('Kind');
      await page.locator('form').getByRole('button', { name: 'New tag', exact: true }).click();
      await expect(page.getByRole('cell', { name: 'Hard', exact: true })).toBeVisible();
      await page.getByRole('button', { name: 'Edit Hard', exact: true }).click();
      await page.getByLabel('Group (optional)', { exact: true }).fill('Skill kind');
      await page.getByRole('button', { name: 'Save tag', exact: true }).click();
      await expect(page.getByRole('cell', { name: 'Skill kind', exact: true })).toBeVisible();
      await page.setViewportSize({ width: 390, height: 844 });
      await expect(page.getByRole('article', { name: 'Hard', exact: true })).toBeVisible();
      await expectNoHorizontalOverflow(page);
      await page.screenshot({ path: info.outputPath('growth-tags-mobile.png'), fullPage: true });
      await page.setViewportSize({ width: 1440, height: 1000 });
      await openPopup(
        page.getByRole('button', { name: 'Apps', exact: true, includeHidden: true }),
        page.getByRole('menu'),
      );
      for (const [label, destination] of [
        ['Organization', organizationOrigin + root],
        ['Personnel', personnelOrigin + root + '/people'],
        ['Growth', growthOrigin + root + '/roadmap'],
        ['Hiring', hiringOrigin + root],
      ])
        await expect(
          page.getByRole('menuitem', { name: new RegExp(`^${label}\\b`) }),
        ).toHaveAttribute('href', destination);
      await page.getByRole('menuitem', { name: 'Personnel', exact: true }).click();
      await expectScreen(
        page,
        personnelOrigin + root + '/people',
        page.getByRole('heading', { name: 'People', exact: true }),
      );
      await openPopup(
        page.getByRole('button', { name: 'Apps', exact: true, includeHidden: true }),
        page.getByRole('menu'),
      );
      await page.getByRole('menuitem', { name: 'Growth', exact: true }).click();
      await expectScreen(
        page,
        growthOrigin + root + '/roadmap',
        page.getByRole('heading', { name: 'My roadmap', exact: true }),
      );
      await openPopup(
        page.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
        page.getByRole('dialog'),
      );
      await page
        .getByRole('navigation', { name: 'Growth', exact: true })
        .getByRole('link', { name: 'Skills', exact: true })
        .click();
      await page.getByRole('button', { name: 'New skill', exact: true }).click();
      await page.getByLabel('Name', { exact: true }).fill('.NET platform');
      await page
        .getByLabel('Description', { exact: true })
        .fill('Build and operate .NET services.');
      await expect(page.getByLabel('Original source text', { exact: true })).toHaveCount(0);
      for (const level of ['Basic', 'Intermediate', 'Advanced', 'Expert']) {
        await page.getByRole('button', { name: level, exact: true }).click();
        const group = page.getByRole('group', { name: level, exact: true });
        await group
          .getByLabel('Level expectations', { exact: true })
          .fill(`Observable ${level} proficiency.`);
        await page
          .getByRole('dialog', { name: level, exact: true })
          .getByRole('button', { name: 'Close', exact: true })
          .click();
      }
      await page.getByRole('button', { name: 'Expert', exact: true }).click();
      const expert = page.getByRole('group', { name: 'Expert', exact: true });
      await expert.getByRole('button', { name: 'Add requirement', exact: true }).click();
      await expert
        .getByLabel('Requirement 1', { exact: true })
        .fill('Demonstrate active production use.');
      await expert.getByLabel('Required experience points (optional)', { exact: true }).fill('2');
      await page
        .getByRole('dialog', { name: 'Expert', exact: true })
        .getByRole('button', { name: 'Close', exact: true })
        .click();
      await page.getByRole('button', { name: 'Compare levels', exact: true }).click();
      await expect(
        page.getByText('Demonstrate active production use.', { exact: true }),
      ).toBeVisible();
      await page.getByRole('button', { name: 'Compare levels', exact: true }).click();
      const publish = page.getByRole('button', { name: 'Publish', exact: true });
      await expect(publish).toBeEnabled();
      await expect(page.getByRole('checkbox', { name: 'Hard', exact: true })).toBeEnabled();
      await page.getByRole('checkbox', { name: 'Hard', exact: true }).check();
      await expect(publish).toBeEnabled();
      await publish.click();
      await expect(page.getByRole('button', { name: 'Revise', exact: true })).toBeVisible();
      const skillSlug = new URL(page.url()).pathname.split('/').at(-1)!;
      const first = await body<Schema['SkillDetail']>(
        await context.request.get(`${growthOrigin}${prefix}/skills/${skillSlug}`),
      );
      expect(first.published!.content).not.toHaveProperty('sourceText');
      expect(first.published!.content.levels.at(-1)!.points[0].requiredXp).toBe(2);
      await expectNoHorizontalOverflow(page);
      await page.screenshot({ path: info.outputPath('growth-skill-desktop.png'), fullPage: true });
      await page.goto(growthOrigin + root + '/target-profiles');
      await page.getByRole('button', { name: 'New job profile', exact: true }).click();
      await page.getByLabel('Name', { exact: true }).fill('Backend Engineer/Senior');
      await page.getByRole('button', { name: 'Add skill', exact: true }).click();
      await page.getByRole('combobox', { name: 'Select a published skill', exact: true }).click();
      await page.getByRole('option', { name: '.NET platform', exact: true }).click();
      await page.getByRole('combobox', { name: 'Select a proficiency level', exact: true }).click();
      await page.getByRole('option', { name: 'Expert', exact: true }).click();
      await page.getByRole('button', { name: 'Add skill', exact: true }).click();
      await page.getByRole('button', { name: '.NET platform', exact: true }).click();
      const requirementEditor = page.getByRole('dialog', {
        name: 'Edit skill requirement',
        exact: true,
      });
      await requirementEditor
        .getByRole('combobox', { name: 'Select a proficiency level', exact: true })
        .click();
      await page.getByRole('option', { name: 'Advanced', exact: true }).click();
      await requirementEditor.getByRole('button', { name: 'Apply', exact: true }).click();
      await page.getByRole('button', { name: '.NET platform', exact: true }).click();
      await requirementEditor
        .getByRole('combobox', { name: 'Select a proficiency level', exact: true })
        .click();
      await page.getByRole('option', { name: 'Expert', exact: true }).click();
      await requirementEditor.getByRole('button', { name: 'Apply', exact: true }).click();
      await expect(page.getByRole('button', { name: 'Publish', exact: true })).toBeEnabled();
      await page.getByRole('button', { name: 'Publish', exact: true }).click();
      await expect(page.getByRole('button', { name: 'Revise', exact: true })).toBeVisible();
      const profileSlug = new URL(page.url()).pathname.split('/').at(-1)!;
      await page.goto(growthOrigin + root + '/skills/' + skillSlug);
      await page.getByRole('button', { name: 'Revise', exact: true }).click();
      await expect(page.getByLabel('Name', { exact: true })).toBeEnabled();
      await page.getByLabel('Name', { exact: true }).fill('Updated .NET expectations');
      await expect(page.getByRole('button', { name: 'Publish', exact: true })).toBeEnabled();
      await page.getByRole('button', { name: 'Publish', exact: true }).click();
      await expect(page.getByRole('button', { name: 'Revise', exact: true })).toBeVisible();
      await page.getByRole('tab', { name: 'Revisions', exact: true }).click();
      await page.getByRole('combobox', { name: 'Published revisions', exact: true }).click();
      await page.getByRole('option', { name: 'Revision 1', exact: true }).click();
      await expect(
        page.getByRole('heading', { name: '.NET platform · Revision 1', exact: true }),
      ).toBeVisible();
      await expect(page.getByLabel('Original source text', { exact: true })).toHaveCount(0);
      const profile = await body<Schema['TargetProfileDetail']>(
        await context.request.get(`${growthOrigin}${prefix}/target-profiles/${profileSlug}`),
      );
      expect(profile.published!.content.requirements[0].revision).toBe(1);
      expect(profile.published!.requirements).toEqual([
        expect.objectContaining({ revision: 1, skillName: '.NET platform', levelLabel: 'Expert' }),
      ]);
      // Pinned names and labels come from the profile read and snapshots, not per-row skill reads.
      const skillRevisionReads: string[] = [];
      const recordSkillRevisionRead = (request: { url(): string }) => {
        if (/\/growth\/skills\/[^/]+\/revisions\/\d+$/.test(new URL(request.url()).pathname))
          skillRevisionReads.push(request.url());
      };
      page.on('request', recordSkillRevisionRead);
      const pinnedLabel = '.NET platform · revision 1 · Expert';
      await page.goto(growthOrigin + root + '/target-profiles/' + profileSlug);
      await page.getByRole('tab', { name: 'Revisions', exact: true }).click();
      await expect(page.getByText(pinnedLabel, { exact: true })).toBeVisible();
      await page.getByRole('tab', { name: 'Change history', exact: true }).click();
      const profileSnapshot = page.waitForResponse(
        (response) =>
          /\/history\/[0-9a-f-]{36}$/.test(new URL(response.url()).pathname) && response.ok(),
      );
      await page.locator('summary').filter({ hasText: 'View saved definition' }).first().click();
      await profileSnapshot;
      await expect(
        page.locator('details[open]').getByText(pinnedLabel, { exact: true }),
      ).toBeVisible();
      page.off('request', recordSkillRevisionRead);
      expect(skillRevisionReads).toEqual([]);
      await page.goto(growthOrigin + root + '/tags');
      await page.getByLabel('Search tags by name or group', { exact: true }).fill('Skill kind');
      await page.getByRole('button', { name: 'More actions for Hard', exact: true }).click();
      await page.getByRole('menuitem', { name: 'Delete Hard', exact: true }).click();
      await page.getByRole('button', { name: 'Cancel', exact: true }).click();
      await expect(page.getByRole('cell', { name: 'Hard', exact: true })).toBeVisible();
      await page.getByRole('button', { name: 'More actions for Hard', exact: true }).click();
      await page.getByRole('menuitem', { name: 'Delete Hard', exact: true }).click();
      await page.getByRole('button', { name: 'Delete tag', exact: true }).click();
      await expect(page.getByText('No tags defined yet.', { exact: true })).toBeVisible();
      const unclassified = await body<Schema['SkillDetail']>(
        await context.request.get(`${growthOrigin}${prefix}/skills/${skillSlug}`),
      );
      expect(unclassified.tagIds).toEqual([]);
      expect(unclassified.published!.number).toBe(2);
      const unchangedProfile = await body<Schema['TargetProfileDetail']>(
        await context.request.get(`${growthOrigin}${prefix}/target-profiles/${profileSlug}`),
      );
      expect(unchangedProfile.published!.content.requirements[0].revision).toBe(1);
      await page.screenshot({ path: info.outputPath('growth-tags-desktop.png'), fullPage: true });

      await page.goto(growthOrigin + root + '/skills');
      await page.getByRole('button', { name: 'Columns', exact: true }).click();
      await page.getByRole('checkbox', { name: 'Show Published', exact: true }).uncheck();
      await page.getByRole('button', { name: 'Done', exact: true }).click();
      await expect(page.getByRole('columnheader', { name: 'Published', exact: true })).toHaveCount(
        0,
      );
      await page.getByRole('button', { name: 'Edit', exact: true }).click();
      await expect(
        page.getByRole('heading', { name: 'Updated .NET expectations', exact: true }),
      ).toBeVisible();
      await page.goto(growthOrigin + root + '/skills');
      await page.getByRole('button', { name: /More actions for/ }).click();
      await page.getByRole('menuitem', { name: 'Archive skill', exact: true }).click();
      await page
        .getByRole('alertdialog')
        .getByRole('button', { name: 'Archive skill', exact: true })
        .click();
      await expect(
        page.getByRole('link', { name: 'Updated .NET expectations', exact: true }),
      ).toHaveCount(0);
      await page.getByRole('combobox', { name: 'State', exact: true }).click();
      await page.getByRole('option', { name: 'Archived', exact: true }).click();
      await expect(
        page.getByRole('link', { name: 'Updated .NET expectations', exact: true }),
      ).toBeVisible();
      await page.setViewportSize({ width: 390, height: 844 });
      await expectNoHorizontalOverflow(page);
      await page.screenshot({
        path: info.outputPath('growth-archived-skill-mobile.png'),
        fullPage: true,
      });
      await page.getByRole('button', { name: /More actions for/ }).click();
      await page.getByRole('menuitem', { name: 'Restore skill', exact: true }).click();
      await page
        .getByRole('alertdialog')
        .getByRole('button', { name: 'Restore skill', exact: true })
        .click();
      await page.getByRole('button', { name: 'New skill', exact: true }).click();
      await page.getByLabel('Name', { exact: true }).fill('Discard this draft');
      await page.getByRole('button', { name: /More actions for/ }).click();
      await page.getByRole('menuitem', { name: 'Delete draft', exact: true }).click();
      await page
        .getByRole('alertdialog')
        .getByRole('button', { name: 'Delete draft', exact: true })
        .click();
      await expectScreen(
        page,
        growthOrigin + root + '/skills',
        page.getByRole('heading', { name: 'Skills', exact: true }),
      );
      await expect(page.getByRole('link', { name: 'Discard this draft', exact: true })).toHaveCount(
        0,
      );
      await page.setViewportSize({ width: 390, height: 844 });
      await openPopup(
        page.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
        page.getByRole('dialog'),
      );
      const navigation = page.getByRole('navigation', { name: 'Growth', exact: true });
      await expectNoHorizontalOverflow(page);
      await navigation.getByRole('link', { name: 'Job profiles', exact: true }).click();
      await page.getByRole('link', { name: 'Backend Engineer/Senior', exact: true }).click();
      await expect(
        page
          .getByRole('region', { name: 'Editor', exact: true })
          .getByRole('article', { name: '.NET platform', exact: true })
          .getByText('Expert', { exact: true }),
      ).toBeVisible();
      await expectNoHorizontalOverflow(page);
      await page.screenshot({ path: info.outputPath('growth-profile-mobile.png'), fullPage: true });
      await page.getByRole('combobox', { name: 'Switch organization', exact: true }).click();
      await page.getByRole('button', { name: 'Manage organizations', exact: true }).click();
      await expectScreen(
        page,
        organizationOrigin + '/?manage=true',
        page.getByRole('heading', { name: 'Your organizations', exact: true }),
      );
      const session = await body<{ csrfToken: string }>(
        await context.request.get(growthOrigin + '/api/session'),
      );
      const headers = { 'X-CSRF-TOKEN': session.csrfToken };
      const requirements: Schema['TargetProfileDraft']['requirements'] = [];
      for (let index = 0; index < 26; index++) {
        let extra = await body<Schema['SkillDetail']>(
          await context.request.post(`${growthOrigin}${prefix}/skills`, { headers }),
        );
        extra = await body<Schema['SkillDetail']>(
          await context.request.put(`${growthOrigin}${prefix}/skills/${extra.slug}/draft`, {
            headers,
            data: {
              expectedVersion: extra.version,
              content: {
                name: `Paging ${String(index).padStart(2, '0')}`,
                description: 'Paged selection fixture',
                levels: [
                  {
                    key: 'basic',
                    label: 'Basic',
                    description: 'Observable evidence',
                    points: [],
                    includesLowerLevels: true,
                    lowerLevelExceptions: '',
                  },
                ],
              },
            },
          }),
        );
        await body(
          await context.request.post(`${growthOrigin}${prefix}/skills/${extra.slug}/publish`, {
            headers,
            data: { expectedVersion: extra.version },
          }),
        );
        if (index < 25)
          requirements.push({ skillSlug: extra.slug, revision: 1, levelKey: 'basic' });
      }
      let pagedProfile = await body<Schema['TargetProfileDetail']>(
        await context.request.post(`${growthOrigin}${prefix}/target-profiles`, { headers }),
      );
      pagedProfile = await body<Schema['TargetProfileDetail']>(
        await context.request.put(
          `${growthOrigin}${prefix}/target-profiles/${pagedProfile.slug}/draft`,
          {
            headers,
            data: {
              expectedVersion: pagedProfile.version,
              content: {
                name: 'Paged requirement profile',
                description: '',
                requirements,
              },
            },
          },
        ),
      );
      await page.setViewportSize({ width: 1440, height: 1000 });
      skillRevisionReads.length = 0;
      page.on('request', recordSkillRevisionRead);
      await page.goto(`${growthOrigin}${root}/target-profiles/${pagedProfile.slug}`);
      const pagedEditor = page.getByRole('region', { name: 'Editor', exact: true });
      for (const name of ['Paging 00', 'Paging 24'])
        await expect(pagedEditor.getByRole('button', { name, exact: true })).toBeVisible();
      await expect(pagedEditor.getByRole('cell', { name: 'Basic', exact: true })).toHaveCount(25);
      page.off('request', recordSkillRevisionRead);
      expect(skillRevisionReads).toEqual([]);
      await page.getByRole('button', { name: 'Add skill', exact: true }).click();
      const selection = page.getByRole('dialog', { name: 'Add skill requirement', exact: true });
      await selection
        .getByRole('combobox', { name: 'Select a published skill', exact: true })
        .fill('Paging');
      await expect(page.getByRole('option', { name: 'Paging 00', exact: true })).toHaveCount(0);
      await page.getByRole('option', { name: 'Paging 25', exact: true }).click();
      const level = selection.getByRole('combobox', {
        name: 'Select a proficiency level',
        exact: true,
      });
      await level.click();
      // Keep the exiting child popup alive: Escape must reach the dirty parent dialog.
      await page.addStyleTag({
        content:
          '[data-slot="combobox-content"][data-ending-style] { animation-duration: 2s !important; }',
      });
      await chooseOption(level, page.getByRole('option', { name: 'Basic', exact: true }));
      await selection.press('Escape');
      await expect(page.getByRole('alertdialog')).toBeVisible();
      await page.getByRole('button', { name: 'Stay on this page', exact: true }).click();
      await expect(
        selection.getByRole('combobox', { name: 'Select a published skill', exact: true }),
      ).toHaveValue('Paging 25');
      await selection.getByRole('button', { name: 'Add skill', exact: true }).click();
      await expect
        .poll(
          async () =>
            (
              await body<Schema['TargetProfileDetail']>(
                await context.request.get(
                  `${growthOrigin}${prefix}/target-profiles/${pagedProfile.slug}`,
                ),
              )
            ).draft!.content.requirements.length,
        )
        .toBe(26);
      for (const role of ['reader', 'outsider']) {
        const viewer = await newAppContext(browser, {
          storageState: ready.sessions[role].path,
        });
        try {
          const response = await viewer.request.get(`${growthOrigin}${prefix}/skills/${skillSlug}`);
          expect(response.status()).toBe(role === 'reader' ? 200 : 403);
          const session = await body<{ csrfToken: string }>(
            await viewer.request.get(growthOrigin + '/api/session'),
          );
          const denied = await viewer.request.post(`${growthOrigin}${prefix}/skills`, {
            headers: { 'X-CSRF-TOKEN': session.csrfToken },
          });
          expect(denied.status()).toBe(403);
          if (role === 'reader') {
            const readPage = await viewer.newPage();
            await readPage.goto(growthOrigin + root + '/skills/' + skillSlug);
            await expect(readPage.getByLabel('Name', { exact: true })).toHaveValue(
              'Updated .NET expectations',
            );
            await expect(readPage.getByLabel('Name', { exact: true })).toBeDisabled();
            await expect(readPage.getByRole('button', { name: 'Revise', exact: true })).toHaveCount(
              0,
            );
          }
        } finally {
          await viewer.close();
        }
      }
    } finally {
      await context.close();
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
});
