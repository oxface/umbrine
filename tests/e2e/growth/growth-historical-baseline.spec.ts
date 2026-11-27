import { execFile } from 'node:child_process';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import { promisify } from 'node:util';
import type { components } from '../../../packages/api-client/src/generated/api';
import {
  browserFixtureDirectory,
  growthOrigin,
  hiringOrigin,
  organizationOrigin,
  personnelOrigin,
} from '../environment';
import { newAppContext, test, expect, type APIResponse } from '../fixtures';
import { expectNoHorizontalOverflow } from '../layout';
import { chooseOption, expectSaved, expectScreen, openPopup } from '../readiness';

const execute = promisify(execFile);
type Schema = components['schemas'];

async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

test('Assigned HR confirms a shared historical rating and Personnel shows its recognized level @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(180000);
  const stamp = Date.now();
  const directory = browserFixtureDirectory('baseline-confirmation', stamp);
  const env = {
    ...process.env,
    UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
    UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
    UMBRINE_REVIEW_ORGANIZATION_NAME: `Baseline review ${stamp.toString(36)}`,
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
    const viewport = { width: 1440, height: 1000 };
    const employee = await newAppContext(browser, {
      storageState: ready.sessions.maintainer.path,
      viewport,
    });
    const hr = await newAppContext(browser, { storageState: ready.sessions.owner.path, viewport });
    try {
      const root = `/organizations/${ready.organizationSlug}`;
      const api = growthOrigin + '/api' + root;
      const history = api + '/growth/me/assessment-history';
      const personName = 'Review Alex Mentor';
      const sourceSkill = 'Container cluster administration';
      const publishedSkill = 'Kubernetes operations';
      const recognizedLevel = 'Works independently';
      const [employeeSession, hrSession] = await Promise.all([
        employee.request.get(growthOrigin + '/api/session').then(body<{ csrfToken: string }>),
        hr.request.get(growthOrigin + '/api/session').then(body<{ csrfToken: string }>),
      ]);
      const asEmployee = { 'X-CSRF-TOKEN': employeeSession.csrfToken };
      const asHr = { 'X-CSRF-TOKEN': hrSession.csrfToken };

      const people = await body<Schema['PersonSummary'][]>(
        await hr.request.get(personnelOrigin + '/api' + root + '/personnel/people'),
      );
      const person = people.find((entry) => entry.displayName === personName)!;
      const skills = api + '/growth/skills';
      let rubric = await body<Schema['SkillDetail']>(
        await hr.request.post(skills, { headers: asHr }),
      );
      rubric = await body<Schema['SkillDetail']>(
        await hr.request.put(`${skills}/${rubric.slug}/draft`, {
          headers: asHr,
          data: {
            expectedVersion: rubric.version,
            content: {
              name: publishedSkill,
              description: 'Operate production Kubernetes clusters.',
              sourceText: '',
              levels: [
                {
                  key: 'independent',
                  label: recognizedLevel,
                  description:
                    'Diagnoses production incidents and maintains clusters independently.',
                  includesLowerLevels: true,
                  lowerLevelExceptions: '',
                  points: [
                    { key: 'recovery', description: 'Restore cluster services.', requiredXp: null },
                  ],
                },
              ],
            },
          },
        }),
      );
      await body(
        await hr.request.post(`${skills}/${rubric.slug}/publish`, {
          headers: asHr,
          data: { expectedVersion: rubric.version },
        }),
      );

      let source = await body<Schema['HistoricalAssessmentDetail']>(
        await employee.request.post(history, { headers: asEmployee }),
      );
      const rating = {
        key: 'clusters',
        sourceLocation: 'Skills!B12',
        category: 'Technical',
        skillName: sourceSkill,
        requiredLevel: '',
        assessedLevel: 'Strong',
        rubricReference: 'External infrastructure rubric',
        narrative: 'Operated production clusters and guided recovery during two incidents.',
        previousFindings: '',
        newEvidence: '',
        remainingGaps: '',
        levelOrder: [],
        contributions: [],
        experience: [],
      };
      source = await body<Schema['HistoricalAssessmentDetail']>(
        await employee.request.put(`${history}/${source.slug}`, {
          headers: asEmployee,
          data: {
            expectedVersion: source.version,
            content: {
              ...source.content,
              title: 'Previous infrastructure assessment',
              asOf: '2025-10-15',
              sourceName: 'Infrastructure assessment, October 2025',
              sourceText: 'Private full source',
              skills: [rating, { ...rating, key: 'other', skillName: 'Private unrelated skill' }],
            },
          },
        }),
      );
      await body(
        await employee.request.post(`${history}/${source.slug}/record`, {
          headers: asEmployee,
          data: { expectedVersion: source.version },
        }),
      );

      const ownPage = await employee.newPage();
      const previous = growthOrigin + root + '/assessment-history/' + source.slug;
      await ownPage.goto(previous);
      await expectScreen(
        ownPage,
        previous,
        ownPage.getByRole('heading', { name: 'Previous infrastructure assessment', exact: true }),
      );
      await ownPage.getByRole('tab', { name: 'Baseline confirmation' }).click();
      await ownPage.getByRole('button', { name: `Share ${sourceSkill} for confirmation` }).click();
      const ownPanel = ownPage.getByRole('tabpanel', { name: 'Baseline confirmation' });
      await expectSaved(ownPanel);
      await expect(ownPanel.getByRole('table').getByText('Awaiting confirmation')).toBeVisible();
      await expectNoHorizontalOverflow(ownPage);
      await ownPage.screenshot({ path: info.outputPath('01-employee-shared.png'), fullPage: true });

      const reviewPage = await hr.newPage();
      const reviewUrl = growthOrigin + root + '/baseline-confirmations';
      const framework = growthOrigin + root + '/skills';
      await reviewPage.goto(framework);
      await expectScreen(
        reviewPage,
        framework,
        reviewPage.getByRole('heading', { name: 'Skills', exact: true }),
      );
      await openPopup(
        reviewPage.getByRole('button', {
          name: 'Open navigation',
          exact: true,
          includeHidden: true,
        }),
        reviewPage.getByRole('dialog'),
      );
      await reviewPage
        .getByRole('navigation', { name: 'Growth', exact: true })
        .getByRole('link', { name: 'Baseline confirmations', exact: true })
        .click();
      await expectScreen(
        reviewPage,
        reviewUrl,
        reviewPage.getByRole('heading', { name: 'Baseline confirmations', exact: true }),
      );
      await reviewPage
        .getByRole('table')
        .getByRole('button', { name: sourceSkill, exact: true })
        .click();
      const panel = reviewPage.getByRole('dialog', { name: personName });
      await expect(panel.getByText(rating.narrative)).toBeVisible();
      await expect(panel.getByText('Private unrelated skill')).toHaveCount(0);
      await expect(panel.getByText('Private full source')).toHaveCount(0);
      const skill = panel.getByRole('combobox', { name: 'Published skill' });
      await openPopup(skill, reviewPage.getByRole('listbox'));
      await chooseOption(
        skill,
        reviewPage.getByRole('option', { name: `${publishedSkill} · revision 1` }),
      );
      const level = panel.getByRole('combobox', { name: 'Supported level' });
      await openPopup(level, reviewPage.getByRole('listbox'));
      await chooseOption(
        level,
        reviewPage.getByRole('option', { name: recognizedLevel, exact: true }),
      );
      await expectNoHorizontalOverflow(reviewPage);
      await reviewPage.screenshot({ path: info.outputPath('02-hr-review.png'), fullPage: true });
      await panel.getByRole('button', { name: 'Confirm baseline', exact: true }).click();
      await expectSaved(panel);
      await expect(panel.getByText(`${publishedSkill} · ${recognizedLevel}`)).toBeVisible();

      const peoplePage = await hr.newPage();
      const profile = personnelOrigin + root + '/people/' + person.slug + '?tab=skill-levels';
      await peoplePage.goto(profile);
      const standing = peoplePage.getByRole('table', { name: 'Confirmed skills' });
      await expectScreen(peoplePage, profile, standing);
      const row = standing.getByRole('row', { name: new RegExp(publishedSkill) });
      await expect(row.getByText(recognizedLevel, { exact: true })).toBeVisible();
      await expect(row.getByText('Historical baseline', { exact: true })).toBeVisible();
      await expect(row.getByText('Original rating Strong')).toBeVisible();
      await expect(row.getByText('Infrastructure assessment, October 2025')).toBeVisible();
      await expect(row.getByText(/Confirmed by/)).toBeVisible();
      await expectNoHorizontalOverflow(peoplePage);
      await peoplePage.screenshot({
        path: info.outputPath('03-personnel-recognized-level.png'),
        fullPage: true,
      });

      await peoplePage.setViewportSize({ width: 390, height: 844 });
      const skillCard = peoplePage.getByRole('article', { name: publishedSkill });
      await expect(skillCard.getByText(recognizedLevel, { exact: true })).toBeVisible();
      await expect(skillCard.getByText('Historical baseline', { exact: true })).toBeVisible();
      await expectNoHorizontalOverflow(peoplePage);
      await peoplePage.screenshot({
        path: info.outputPath('04-personnel-mobile.png'),
        fullPage: true,
      });

      await ownPage.reload();
      await expect(
        ownPage.getByRole('table').getByText(`${publishedSkill} · ${recognizedLevel}`),
      ).toBeVisible();
    } finally {
      await Promise.all([hr.close(), employee.close()]);
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
});
