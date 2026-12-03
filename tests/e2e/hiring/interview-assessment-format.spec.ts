import { newAppContext, expect, test } from '../fixtures';
import { execFile } from 'node:child_process';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import { promisify } from 'node:util';
import {
  browserFixtureDirectory,
  growthOrigin,
  hiringOrigin,
  organizationOrigin,
  personnelOrigin,
} from '../environment';
import { expectNoHorizontalOverflow } from '../layout';
import { deferred, expectSaved, expectScreen } from '../readiness';

const execute = promisify(execFile);

test('Interview assessment format defaults save separately and persist on mobile', async ({
  browser,
}) => {
  test.setTimeout(180_000);
  const stamp = Date.now();
  const directory = browserFixtureDirectory('assessment-formats', stamp);
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'hiring',
        UMBRINE_REVIEW_ORGANIZATION_ORIGIN: organizationOrigin,
        UMBRINE_REVIEW_PERSONNEL_ORIGIN: personnelOrigin,
        UMBRINE_REVIEW_HIRING_ORIGIN: hiringOrigin,
        UMBRINE_REVIEW_GROWTH_ORIGIN: growthOrigin,
        UMBRINE_REVIEW_IDENTITY_ORIGIN: process.env.UMBRINE_E2E_IDENTITY_ORIGIN,
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Assessment formats ${stamp}`,
      },
    });
    const ready = JSON.parse(await readFile(join(directory, 'ready.json'), 'utf8')) as {
      organizationSlug: string;
      sessions: { owner: { path: string } };
    };
    const context = await newAppContext(browser, { storageState: ready.sessions.owner.path });
    try {
      const page = await context.newPage();
      const settingsUrl = `${hiringOrigin}/organizations/${ready.organizationSlug}/settings/interview-assessment-format`;
      const summary = page.getByRole('textbox', { name: 'Overall summary' });
      const finding = page.getByRole('textbox', { name: 'Per-criterion finding' });
      const save = page.getByRole('button', { name: 'Save formats', exact: true });

      await page.goto(settingsUrl);
      await expectScreen(page, settingsUrl, summary);
      await summary.fill('Strengths\n\n- Use one bullet per observation.');
      await finding.fill('Use an Observation: label and a short paragraph.');
      await expect(save).toBeEnabled();
      const before = await page.request.get(
        `${hiringOrigin}/api/organizations/${ready.organizationSlug}/hiring/interview-report-format-defaults`,
      );
      await expect(before).toBeOK();
      expect(await before.json()).toMatchObject({ overallSummary: null, criterionFinding: null });
      await save.click();
      await expectSaved(page);
      await page.setViewportSize({ width: 390, height: 844 });
      await page.reload();
      await expectScreen(page, settingsUrl, summary);
      await expect(summary).toHaveValue('Strengths\n\n- Use one bullet per observation.');
      await expect(finding).toHaveValue('Use an Observation: label and a short paragraph.');
      await expectNoHorizontalOverflow(page);
      await summary.fill('');
      await save.click();
      await expectSaved(page);
      await page.reload();
      await expectScreen(page, settingsUrl, summary);
      await expect(summary).toHaveValue('');
      await expect(finding).toHaveValue('Use an Observation: label and a short paragraph.');

      const settingsPath = `**/api/organizations/${ready.organizationSlug}/hiring/interview-report-format-defaults`;
      const refetched = page.waitForResponse(
        (response) =>
          response.url().endsWith('/interview-report-format-defaults') &&
          response.request().method() === 'GET',
      );
      await page.route(settingsPath, (route) =>
        route.request().method() === 'GET'
          ? route.fulfill({
              json: { version: 3, overallSummary: 'Newer saved summary', criterionFinding: null },
            })
          : route.fallback(),
      );
      await page.evaluate(() => window.dispatchEvent(new Event('visibilitychange')));
      await refetched;
      await expect(summary).toHaveValue('Newer saved summary');
      await expect(finding).toHaveValue('');

      let submittedVersion: number | undefined;
      let readStatus = 503;
      await page.unroute(settingsPath);
      await page.route(settingsPath, (route) => {
        if (route.request().method() === 'PUT') {
          const body = route.request().postDataJSON() as { expectedVersion: string | number };
          submittedVersion = Number(body.expectedVersion);
          return route.fulfill({
            status: 409,
            json: { type: 'urn:umbrine:problem:record.conflict' },
          });
        }
        return route.fulfill({
          status: readStatus,
          json: { type: 'urn:umbrine:problem:operation.failed' },
        });
      });
      await summary.fill('Unsubmitted format instructions');
      await save.click();
      const reload = page.getByRole('button', { name: 'Reload saved formats' });
      const confirm = page.getByRole('alertdialog').getByRole('button', { name: 'Leave page' });
      await expect(reload).toBeVisible();
      expect(submittedVersion).toBe(3);
      await reload.click();
      const transientRead = page.waitForResponse(
        (response) =>
          response.url().endsWith('/interview-report-format-defaults') && response.status() === 503,
      );
      await confirm.click();
      await transientRead;
      const retry = page.getByRole('button', { name: 'Try again' });
      await expect(retry).toBeVisible();
      await expect(summary).toHaveValue('Unsubmitted format instructions');

      readStatus = 403;
      await reload.click();
      await confirm.click();
      await expect(summary).toHaveCount(0);
      await expect(finding).toHaveCount(0);

      readStatus = 503;
      const retryRead = page.waitForResponse(
        (response) =>
          response.url().endsWith('/interview-report-format-defaults') && response.status() === 503,
      );
      await retry.click();
      await retryRead;
      await expect(summary).toHaveCount(0);
      await expect(finding).toHaveCount(0);

      await page.unroute(settingsPath);
      await retry.click();
      await expect(summary).toHaveValue('');
      await expect(finding).toHaveValue('Use an Observation: label and a short paragraph.');

      const readStarted = deferred();
      const releaseRefusal = deferred();
      await page.route(settingsPath, async (route) => {
        if (route.request().method() === 'PUT') {
          await route.fulfill({
            json: { version: 3, overallSummary: 'Write acknowledged', criterionFinding: null },
          });
          return;
        }
        readStarted.resolve();
        await releaseRefusal.promise;
        await route.fulfill({
          status: 403,
          json: { type: 'urn:umbrine:problem:operation.failed' },
        });
      });
      await summary.fill('A last edit');
      await page.evaluate(() => window.dispatchEvent(new Event('visibilitychange')));
      await readStarted.promise;
      await save.click();
      try {
        await expect(summary).toHaveValue('Write acknowledged');
      } finally {
        releaseRefusal.resolve();
      }
      await expect(summary).toHaveCount(0);
      await expect(finding).toHaveCount(0);
    } finally {
      await context.close();
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
});
