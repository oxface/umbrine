import { expect, test, type APIResponse } from '@playwright/test';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { readFile, rm } from 'node:fs/promises';
import { join, resolve } from 'node:path';
import { organizationOrigin, personnelOrigin, hiringOrigin, growthOrigin } from './environment';
import { expectNoHorizontalOverflow } from './layout';
import type { components } from '../../packages/api-client/src/generated/api';
const execute = promisify(execFile);
type Schema = components['schemas'];
async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

test('Growth framework preserves pasted wording and pinned profile requirements with independent read access @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(240000);
  const stamp = Date.now();
  const directory = resolve('.artifacts/browser-review', `growth-${stamp}`);
  const env = {
    ...process.env,
    UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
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
    const context = await browser.newContext({
      storageState: ready.sessions.maintainer.path,
      ignoreHTTPSErrors: true,
      viewport: { width: 1440, height: 1000 },
    });
    try {
      const page = await context.newPage();
      const root = `/organizations/${ready.organizationSlug}`;
      const prefix = `/api${root}/growth`;
      await page.goto(growthOrigin + root + '/tags');
      await page.getByLabel('Tag name', { exact: true }).fill('Hard');
      await page.getByLabel('Group (optional)', { exact: true }).fill('Kind');
      await page.getByRole('button', { name: 'New tag', exact: true }).click();
      await expect(page.getByRole('heading', { name: 'Hard', exact: true })).toBeVisible();
      await page.getByRole('button', { name: 'Apps', exact: true }).click();
      for (const [label, destination] of [
        ['Organization', organizationOrigin + root],
        ['Personnel', personnelOrigin + root + '/people'],
        ['Growth', growthOrigin + root + '/skills'],
        ['Hiring', hiringOrigin + root + '/criteria'],
      ])
        await expect(
          page.getByRole('menuitem', { name: new RegExp(`^${label}\\b`) }),
        ).toHaveAttribute('href', destination);
      await page.getByRole('menuitem', { name: 'Personnel', exact: true }).click();
      await expect(page).toHaveURL(personnelOrigin + root + '/people');
      await page.getByRole('button', { name: 'Apps', exact: true }).click();
      await page.getByRole('menuitem', { name: 'Growth', exact: true }).click();
      await expect(page).toHaveURL(growthOrigin + root + '/skills');
      await page.getByRole('button', { name: 'New skill', exact: true }).click();
      await page.getByLabel('Name', { exact: true }).fill('.NET platform');
      await page
        .getByLabel('Description', { exact: true })
        .fill('Build and operate .NET services.');
      const source =
        '  Exact original expectations\nUse async; preserve this example.\n\nActive use: 1 XP per six months.  ';
      await page.getByLabel('Original source text', { exact: true }).fill(source);
      for (const level of ['Basic', 'Intermediate', 'Advanced', 'Expert']) {
        const group = page.getByRole('group', { name: level, exact: true });
        await group
          .getByLabel('Level expectations', { exact: true })
          .fill(`Observable ${level} proficiency.`);
      }
      const expert = page.getByRole('group', { name: 'Expert', exact: true });
      await expert.getByRole('button', { name: 'Add requirement', exact: true }).click();
      await expert
        .getByLabel('Requirement 1', { exact: true })
        .fill('Demonstrate active production use.');
      await expert.getByLabel('Required experience points (optional)', { exact: true }).fill('2');
      const publish = page.getByRole('button', { name: 'Publish', exact: true });
      await expect(publish).toBeEnabled();
      await expect(page.getByRole('checkbox', { name: 'Hard', exact: true })).toBeEnabled();
      await page.getByRole('checkbox', { name: 'Hard', exact: true }).check();
      await expect(publish).toBeEnabled();
      await publish.click();
      await expect(
        page.getByRole('button', { name: 'Start a revision', exact: true }),
      ).toBeVisible();
      const skillSlug = new URL(page.url()).pathname.split('/').at(-1)!;
      const first = await body<Schema['SkillDetail']>(
        await context.request.get(`${growthOrigin}${prefix}/skills/${skillSlug}`),
      );
      expect(first.published!.content.sourceText).toBe(source);
      expect(first.published!.content.levels.at(-1)!.points[0].requiredXp).toBe(2);
      await expectNoHorizontalOverflow(page);
      await page.screenshot({ path: info.outputPath('growth-skill-desktop.png'), fullPage: true });
      await page.goto(growthOrigin + root + '/target-profiles');
      await page.getByRole('button', { name: 'New target profile', exact: true }).click();
      await page.getByLabel('Name', { exact: true }).fill('Backend Engineer/Senior');
      await page
        .getByLabel('Original source text', { exact: true })
        .fill('Original career expectations.');
      await page.getByRole('combobox', { name: 'Select a published skill', exact: true }).click();
      await page.getByRole('option', { name: '.NET platform', exact: true }).click();
      await page.getByRole('combobox', { name: 'Select a proficiency level', exact: true }).click();
      await page.getByRole('option', { name: 'Expert', exact: true }).click();
      await page.getByRole('button', { name: 'Add skill requirement', exact: true }).click();
      await expect(page.getByRole('button', { name: 'Publish', exact: true })).toBeEnabled();
      await page.getByRole('button', { name: 'Publish', exact: true }).click();
      await expect(
        page.getByRole('button', { name: 'Start a revision', exact: true }),
      ).toBeVisible();
      const profileSlug = new URL(page.url()).pathname.split('/').at(-1)!;
      await page.goto(growthOrigin + root + '/skills/' + skillSlug);
      await page.getByRole('button', { name: 'Start a revision', exact: true }).click();
      await expect(page.getByLabel('Name', { exact: true })).toBeEnabled();
      await page.getByLabel('Name', { exact: true }).fill('Updated .NET expectations');
      await expect(page.getByRole('button', { name: 'Publish', exact: true })).toBeEnabled();
      await page.getByRole('button', { name: 'Publish', exact: true }).click();
      await expect(
        page.getByRole('button', { name: 'Start a revision', exact: true }),
      ).toBeVisible();
      await page.getByRole('combobox', { name: 'Published revisions', exact: true }).click();
      await page.getByRole('option', { name: 'Revision 1', exact: true }).click();
      await expect(page.getByRole('heading', { name: '.NET platform', exact: true })).toBeVisible();
      await expect(page.getByLabel('Original source text', { exact: true })).toHaveValue(source);
      const profile = await body<Schema['TargetProfileDetail']>(
        await context.request.get(`${growthOrigin}${prefix}/target-profiles/${profileSlug}`),
      );
      expect(profile.published!.content.requirements[0].revision).toBe(1);
      await page.setViewportSize({ width: 390, height: 844 });
      await page.getByRole('button', { name: 'Open navigation', exact: true }).click();
      const navigation = page.getByRole('navigation', { name: 'Growth', exact: true });
      await expectNoHorizontalOverflow(page);
      await navigation.getByRole('link', { name: 'Target profiles', exact: true }).click();
      await page.getByRole('link', { name: 'Backend Engineer/Senior', exact: true }).click();
      await expect(
        page.getByText('.NET platform · revision 1 · Expert', { exact: true }),
      ).toBeVisible();
      await expectNoHorizontalOverflow(page);
      await page.screenshot({ path: info.outputPath('growth-profile-mobile.png'), fullPage: true });
      await page.getByRole('button', { name: 'Switch organization', exact: true }).click();
      await page.getByRole('menuitem', { name: 'Manage organizations', exact: true }).click();
      await expect(page).toHaveURL(organizationOrigin + '/?manage=true');
      await expect(
        page.getByRole('heading', { name: 'Your organizations', exact: true }),
      ).toBeVisible();
      for (const role of ['reader', 'outsider']) {
        const viewer = await browser.newContext({
          storageState: ready.sessions[role].path,
          ignoreHTTPSErrors: true,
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
            await expect(
              readPage.getByRole('button', { name: 'Start a revision', exact: true }),
            ).toHaveCount(0);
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
