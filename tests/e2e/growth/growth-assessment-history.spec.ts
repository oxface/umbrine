import { expectAddress, expectScreen, expectSaved } from '../readiness';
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
type Assessment = components['schemas']['HistoricalAssessmentDetail'];
async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}
test('Historical assessment keeps source text, scoped XP and corrections separate from native review approval @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(240000);
  const stamp = Date.now();
  const directory = browserFixtureDirectory('assessment-history', stamp);
  const env = {
    ...process.env,
    UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
    UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
    UMBRINE_REVIEW_ORGANIZATION_NAME: `Historical sources ${stamp}`,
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
      const root = `/organizations/${ready.organizationSlug}/assessment-history`;
      const api = `${growthOrigin}/api/organizations/${ready.organizationSlug}/growth/me/assessment-history`;
      const session = await body<{ csrfToken: string }>(
        await context.request.get(growthOrigin + '/api/session'),
      );
      const headers = { 'X-CSRF-TOKEN': session.csrfToken };
      let record = await body<Assessment>(await context.request.post(api, { headers }));
      record = await body<Assessment>(
        await context.request.put(`${api}/${record.slug}`, {
          headers,
          data: {
            expectedVersion: record.version,
            content: {
              ...record.content,
              title: 'Previous external assessment',
              sourceName: 'Original.xlsx',
              sourceText: '',
              notes: 'Original rubric/version is unknown.',
              participants: [{ key: 'pm', name: 'Original PM', role: 'Manager' }],
              skills: [
                {
                  key: 'skill',
                  sourceLocation: 'Sheet!A4:D4',
                  category: 'Hard',
                  skillName: 'Database operations',
                  requiredLevel: 'Good',
                  assessedLevel: 'Strong',
                  rubricReference: 'Unknown original rubric',
                  narrative: '  Source evidence\r\n',
                  previousFindings: '',
                  newEvidence: '',
                  remainingGaps: '',
                  levelOrder: ['Basic', 'Good', 'Strong', 'Expert'],
                  contributions: [
                    {
                      participantKey: 'pm',
                      assessedLevel: 'Strong',
                      narrative: 'Original attributed feedback',
                    },
                  ],
                  experience: [
                    {
                      key: 'xp',
                      xp: 1.25,
                      scope: 'Active production use only',
                      evidence: 'Original XP claim, not verified',
                      sourceLocation: 'Sheet!D4',
                    },
                  ],
                },
              ],
              conclusions: [
                {
                  key: 'overall',
                  participantKey: 'pm',
                  section: 'Overall recommendation',
                  text: 'Source conclusion stays attributable.',
                  sourceLocation: 'Sheet!B60',
                },
              ],
              reportedSummaries: [
                { category: 'Hard', exceeds: 0, meets: 99, below: 0, unassessed: 0 },
              ],
            },
          },
        }),
      );
      const page = await context.newPage();
      await page.goto(`${growthOrigin}${root}/${record.slug}`);
      await expectScreen(
        page,
        `${growthOrigin}${root}/${record.slug}`,
        page.getByRole('heading', { name: 'Previous external assessment', exact: true }),
      );
      await page
        .getByLabel('Source limitations and notes', { exact: true })
        .fill('Original rubric/version remains unknown.');
      await expectSaved(page);
      await page.getByRole('button', { name: 'Record historical source', exact: true }).click();
      await expect(page.getByText('Recorded source', { exact: true })).toBeVisible();
      await expect(page.getByLabel('Assessment title', { exact: true })).toHaveCount(0);
      await expect(page.getByText('Matches target: 99', { exact: true })).toBeVisible();
      await page.getByRole('tab', { name: 'Skills', exact: true }).click();
      await page.getByRole('button', { name: 'Database operations', exact: true }).click();
      const skillEditor = page.getByRole('dialog', { name: 'Database operations', exact: true });
      await skillEditor.getByRole('tab', { name: 'Experience', exact: true }).click();
      await expect(page.getByText('Active production use only', { exact: true })).toBeVisible();
      await expect(page.getByText('Claimed XP (if stated): 1.25', { exact: true })).toBeVisible();
      await expectAddress(page, /tab=skills/);
      await expectAddress(page, /skill=/);
      await skillEditor.getByRole('button', { name: 'Close', exact: true }).click();
      await page.getByRole('tab', { name: 'Conclusions', exact: true }).click();
      await page.getByText('Overall recommendation · Original PM', { exact: true }).click();
      await expect(
        page.getByText('Source conclusion stays attributable.', { exact: true }),
      ).toBeVisible();
      await page.getByRole('tab', { name: 'Overview', exact: true }).click();
      await page.goBack();
      await expect(page.getByRole('tab', { name: 'Conclusions', exact: true })).toHaveAttribute(
        'aria-selected',
        'true',
      );
      await page.goForward();
      await expect(page.getByRole('tab', { name: 'Overview', exact: true })).toHaveAttribute(
        'aria-selected',
        'true',
      );
      await expectNoHorizontalOverflow(page);
      await page.screenshot({
        path: info.outputPath('historical-source-desktop.png'),
        fullPage: true,
      });
      await page
        .getByLabel('Reason for correcting this transcription', { exact: true })
        .fill('Fix source wording only');
      await page.getByRole('button', { name: 'Correct transcription', exact: true }).click();
      await expect(page.getByLabel('Assessment title', { exact: true })).toBeVisible();
      await page
        .getByLabel('Assessment title', { exact: true })
        .fill('Corrected external transcription');
      await expectSaved(page);
      await page.getByRole('button', { name: 'Record historical source', exact: true }).click();
      await expect(page.getByText('Recorded source', { exact: true })).toBeVisible();
      await page.getByRole('tab', { name: 'Transcription history', exact: true }).click();
      const previous = page
        .locator('details')
        .filter({ has: page.locator('summary', { hasText: 'Historical source recorded' }) });
      // Open a retained older recording, not the corrected current snapshot. The page carries
      // summaries only; expanding the entry reads that one snapshot.
      const snapshotRead = page.waitForResponse(
        (response) =>
          /\/history\/[0-9a-f-]{36}$/.test(new URL(response.url()).pathname) && response.ok(),
      );
      await page
        .getByText(/^Historical source recorded ·/)
        .last()
        .click();
      await snapshotRead;
      await expect(page.getByText('Previous external assessment', { exact: true })).toBeVisible();
      expect(await previous.count()).toBeGreaterThan(0);
      const stored = await body<Assessment>(await context.request.get(`${api}/${record.slug}`));
      expect(stored.content.sourceText).toBe('');
      expect(stored.content.skills[0].narrative).toBe('  Source evidence\r\n');
      expect(stored.content.skills[0].experience[0].xp).toBe(1.25);
      expect(stored.state).toBe('recorded');
      await page.setViewportSize({ width: 390, height: 844 });
      await expectNoHorizontalOverflow(page);
      await page.screenshot({
        path: info.outputPath('historical-source-mobile.png'),
        fullPage: true,
      });
      await page.goto(growthOrigin + root);
      await expect(
        page.getByRole('link', { name: 'Corrected external transcription', exact: true }),
      ).toBeVisible();
      await expectNoHorizontalOverflow(page);
      for (const role of ['reader', 'outsider']) {
        const denied = await newAppContext(browser, {
          storageState: ready.sessions[role].path,
        });
        try {
          expect((await denied.request.get(`${api}/${record.slug}`)).status()).toBe(403);
        } finally {
          await denied.close();
        }
      }
    } finally {
      await context.close();
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
});
