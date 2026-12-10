import { newAppContext, test, expect, type APIResponse, type BrowserContext } from '../fixtures';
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
async function headers(context: BrowserContext) {
  const session = await body<{ csrfToken: string }>(
    await context.request.get(growthOrigin + '/api/session'),
  );
  return { 'X-CSRF-TOKEN': session.csrfToken };
}

test('Mentoring assignments share saved roadmaps with scoped readers and revoke open desktop/mobile views @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(240000);
  const stamp = Date.now();
  const directory = browserFixtureDirectory('mentoring', stamp);
  const contexts: BrowserContext[] = [];
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Mentoring ${stamp}`,
        UMBRINE_REVIEW_ORGANIZATION_ORIGIN: organizationOrigin,
        UMBRINE_REVIEW_PERSONNEL_ORIGIN: personnelOrigin,
        UMBRINE_REVIEW_HIRING_ORIGIN: hiringOrigin,
        UMBRINE_REVIEW_GROWTH_ORIGIN: growthOrigin,
        UMBRINE_REVIEW_IDENTITY_ORIGIN: process.env.UMBRINE_E2E_IDENTITY_ORIGIN,
      },
    });
    const ready = JSON.parse(await readFile(join(directory, 'ready.json'), 'utf8')) as {
      organizationSlug: string;
      sessions: Record<string, { path: string; userId: string }>;
    };
    for (const role of ['owner', 'maintainer', 'reader'])
      contexts.push(
        await newAppContext(browser, {
          storageState: ready.sessions[role].path,

          viewport: { width: 1440, height: 1000 },
        }),
      );
    const [owner, employee, reader] = contexts;
    const ownerHeaders = await headers(owner);
    const employeeHeaders = await headers(employee);
    const readerHeaders = await headers(reader);
    const root = `/organizations/${ready.organizationSlug}`;
    const api = `${growthOrigin}/api${root}`;
    const people = await body<Schema['PersonSummary'][]>(
      await owner.request.get(api + '/personnel/people'),
    );
    const subject = people.find((person) => person.displayName === 'Review Alex Mentor')!;
    for (const [role, name] of [
      ['owner', 'Mentoring coordinator'],
      ['reader', 'Mentoring reader'],
    ] as const) {
      let person = await body<Schema['PersonDetail']>(
        await owner.request.post(api + '/personnel/people', {
          headers: ownerHeaders,
          data: { displayName: name, contactEmail: null },
        }),
      );
      person = await body<Schema['PersonDetail']>(
        await owner.request.post(`${api}/personnel/people/${person.slug}/apply`, {
          headers: ownerHeaders,
          data: { expectedVersion: person.version },
        }),
      );
      await body(
        await owner.request.put(`${api}/personnel/people/${person.slug}/account`, {
          headers: ownerHeaders,
          data: { userId: ready.sessions[role].userId, expectedVersion: person.version },
        }),
      );
    }
    await body(
      await owner.request.put(`${api}/business-grants/${ready.sessions.reader.userId}`, {
        headers: ownerHeaders,
        data: { permission: 'growth.roadmap.view-assigned', isGranted: true, expectedVersion: 0 },
      }),
    );
    expect(
      (await owner.request.get(`${api}/growth/shared-roadmaps/${subject.slug}`)).status(),
    ).toBe(404);
    const page = await owner.newPage();
    await page.goto(growthOrigin + root + '/mentoring');
    await page.getByLabel('Search people').fill('Review Alex Mentor');
    await page
      .getByRole('button', { name: 'Manage participants for Review Alex Mentor', exact: true })
      .click();
    const panel = page.getByRole('dialog', { name: 'Review Alex Mentor', exact: true });
    await expect(panel).toBeVisible();
    await panel
      .getByRole('combobox', { name: 'Select a participant', exact: true })
      .fill('Mentoring coordinator');
    await page.getByRole('option', { name: 'Mentoring coordinator', exact: true }).click();
    await expect(page.getByRole('listbox')).toHaveCount(0);
    await panel.getByRole('button', { name: 'Add', exact: true }).click();
    await expect(panel.getByRole('row').filter({ hasText: 'Mentoring coordinator' })).toBeVisible();
    await panel
      .getByRole('combobox', { name: 'Select a participant', exact: true })
      .fill('Mentoring reader');
    await page.getByRole('option', { name: 'Mentoring reader', exact: true }).click();
    await expect(page.getByRole('listbox')).toHaveCount(0);
    await panel.getByRole('combobox', { name: 'Select participation', exact: true }).click();
    await page.getByRole('option', { name: 'Reader', exact: true }).click();
    await expect(page.getByRole('listbox')).toHaveCount(0);
    await panel.getByRole('button', { name: 'Add', exact: true }).click();
    await expect(panel.getByRole('row').filter({ hasText: 'Mentoring reader' })).toBeVisible();
    await expectNoHorizontalOverflow(page);
    await page.screenshot({
      path: info.outputPath('mentoring-coordinator-desktop.png'),
      fullPage: true,
    });
    await page.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(page);
    await page.screenshot({
      path: info.outputPath('mentoring-coordinator-mobile.png'),
      fullPage: true,
    });
    await page.setViewportSize({ width: 1440, height: 1000 });
    const readerPage = await reader.newPage();
    await readerPage.goto(growthOrigin + root + '/shared-roadmaps');
    await readerPage.getByRole('link', { name: 'Review Alex Mentor', exact: true }).click();
    await expect(
      readerPage.getByText(
        'There is no active roadmap. Previous roadmaps remain available in Roadmap history.',
        { exact: false },
      ),
    ).toBeVisible();

    let skill = await body<Schema['SkillDetail']>(
      await employee.request.post(api + '/growth/skills', { headers: employeeHeaders }),
    );
    skill = await body<Schema['SkillDetail']>(
      await employee.request.put(`${api}/growth/skills/${skill.slug}/draft`, {
        headers: employeeHeaders,
        data: {
          expectedVersion: skill.version,
          content: {
            name: 'Safe rollback',
            description: '',
            sourceText: '',
            levels: [
              {
                key: 'basic',
                label: 'Basic',
                description: 'Explain a tested rollback.',
                points: [],
              },
              {
                key: 'expert',
                label: 'Expert',
                description: 'Lead production rollback exercises.',
                points: [],
              },
            ],
          },
        },
      }),
    );
    skill = await body<Schema['SkillDetail']>(
      await employee.request.post(`${api}/growth/skills/${skill.slug}/publish`, {
        headers: employeeHeaders,
        data: { expectedVersion: skill.version },
      }),
    );
    let profile = await body<Schema['TargetProfileDetail']>(
      await employee.request.post(api + '/growth/target-profiles', { headers: employeeHeaders }),
    );
    profile = await body<Schema['TargetProfileDetail']>(
      await employee.request.put(`${api}/growth/target-profiles/${profile.slug}/draft`, {
        headers: employeeHeaders,
        data: {
          expectedVersion: profile.version,
          content: {
            name: 'Backend engineer',
            description: '',
            sourceText: '',
            requirements: [{ skillSlug: skill.slug, revision: 1, levelKey: 'expert' }],
          },
        },
      }),
    );
    profile = await body<Schema['TargetProfileDetail']>(
      await employee.request.post(`${api}/growth/target-profiles/${profile.slug}/publish`, {
        headers: employeeHeaders,
        data: { expectedVersion: profile.version },
      }),
    );
    let plan = await body<Schema['RoadmapDetail']>(
      await employee.request.post(api + '/growth/me/roadmap', { headers: employeeHeaders }),
    );
    plan = await body<Schema['RoadmapDetail']>(
      await employee.request.put(`${api}/growth/me/roadmaps/${plan.id}`, {
        headers: employeeHeaders,
        data: {
          expectedVersion: plan.version,
          title: 'First shared roadmap',
          content: {
            ...plan.content,
            notes: 'Saved planning context shared with mentors.',
            targetProfile: { slug: profile.slug, revision: 1 },
            baselines: [
              {
                skillSlug: skill.slug,
                revision: 1,
                levelKey: 'basic',
                assessedOn: '2025-04-01',
                source: 'Previous review',
                notes: 'Provisional source',
              },
            ],
          },
        },
      }),
    );
    let objective = await body<Schema['RoadmapObjectiveDetail']>(
      await employee.request.post(`${api}/growth/me/roadmaps/${plan.id}/objectives`, {
        headers: employeeHeaders,
      }),
    );
    objective = await body<Schema['RoadmapObjectiveDetail']>(
      await employee.request.put(`${api}/growth/me/roadmap/objectives/${objective.slug}`, {
        headers: employeeHeaders,
        data: {
          expectedVersion: objective.version,
          content: {
            ...objective.content,
            title: 'Practice rollback',
            activities: 'Run a rollback exercise',
            evidenceExpectations: 'A tested runbook',
            dueOn: '2025-01-01',
            requirements: [
              { skillSlug: skill.slug, revision: 1, levelKey: 'expert', pointKey: null },
            ],
            progress: [
              {
                key: 'proof',
                recordedOn: '2026-01-01',
                notes: 'The rollback was verified with the team.',
                evidence: [
                  {
                    label: 'Runbook',
                    url: 'https://example.test/rollback',
                    suppliedText: 'Exact saved evidence supplied by the employee.',
                  },
                ],
              },
            ],
          },
        },
      }),
    );
    const employeePage = await employee.newPage();
    await employeePage.goto(growthOrigin + root + '/roadmap?tab=participants');
    await expect(
      employeePage.getByRole('cell', { name: 'Mentoring reader', exact: true }),
    ).toBeVisible();
    await expect(employeePage.getByRole('button', { name: 'Add', exact: true })).toHaveCount(0);

    await readerPage.reload();
    await expect(readerPage.getByText('Plan read only', { exact: true })).toBeVisible();
    await expect(
      readerPage.getByRole('heading', { name: 'Backend engineer', exact: true }),
    ).toBeVisible();
    await expect(
      readerPage
        .getByRole('table', { name: 'Planning gaps', exact: true })
        .getByText('Below target · level gap: 1', { exact: true }),
    ).toBeVisible();
    await readerPage.getByRole('tab', { name: 'Starting levels', exact: true }).click();
    await readerPage.getByRole('button', { name: 'View requirements', exact: true }).click();
    const baselinePanel = readerPage.getByRole('dialog', { name: 'Starting levels', exact: true });
    await expect(baselinePanel.getByText('Previous review', { exact: true })).toBeVisible();
    await expect(baselinePanel.getByText('Self-reported source', { exact: true })).toBeVisible();
    await expect(
      baselinePanel.getByText('Provisional · self-reported', { exact: true }),
    ).toBeVisible();
    await expect(
      baselinePanel.getByText('Approved source · planning snapshot', { exact: true }),
    ).toHaveCount(0);
    await expect(baselinePanel.getByRole('textbox')).toHaveCount(0);
    await baselinePanel.getByRole('button', { name: 'Close', exact: true }).click();
    await readerPage.getByRole('tab', { name: 'Objectives', exact: true }).click();
    await expect(readerPage.getByRole('button', { name: '1 Planned', exact: true })).toBeVisible();
    await readerPage.getByRole('button', { name: '0 In progress', exact: true }).click();
    await expect(
      readerPage.getByText('No objectives match this view.', { exact: true }),
    ).toBeVisible();
    await readerPage.getByRole('button', { name: '1 Planned', exact: true }).click();
    await expect(readerPage.getByText('Overdue', { exact: true })).toBeVisible();

    await readerPage.getByRole('link', { name: 'Practice rollback', exact: true }).click();
    const objectivePanel = readerPage.getByRole('dialog', {
      name: 'Practice rollback',
      exact: true,
    });
    await expect(
      objectivePanel.getByText('Run a rollback exercise', { exact: true }),
    ).toBeVisible();
    await expect(objectivePanel.getByRole('textbox')).toHaveCount(0);
    await expect(
      objectivePanel.getByRole('button', { name: 'Start work', exact: true }),
    ).toHaveCount(0);
    await objectivePanel.getByRole('tab', { name: 'Progress', exact: true }).click();
    await expect(
      objectivePanel.getByText('Exact saved evidence supplied by the employee.', { exact: true }),
    ).toBeVisible();
    await expectNoHorizontalOverflow(readerPage);
    await readerPage.screenshot({
      path: info.outputPath('shared-objective-desktop.png'),
      fullPage: true,
    });
    await readerPage.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(readerPage);
    await readerPage.screenshot({
      path: info.outputPath('shared-objective-mobile.png'),
      fullPage: true,
    });
    await readerPage.reload();
    await expect(
      readerPage.getByRole('dialog', { name: 'Practice rollback', exact: true }),
    ).toBeVisible();
    expect(
      (
        await reader.request.put(`${api}/growth/me/roadmap/objectives/${objective.slug}`, {
          headers: readerHeaders,
          data: { content: objective.content, expectedVersion: objective.version },
        })
      ).status(),
    ).toBe(403);
    expect((await reader.request.get(`${api}/growth/mentoring/${subject.slug}`)).status()).toBe(
      403,
    );
    await body(
      await employee.request.post(`${api}/growth/me/roadmaps/${plan.id}/close`, {
        headers: employeeHeaders,
        data: { expectedVersion: plan.version },
      }),
    );
    const nextPlan = await body<Schema['RoadmapDetail']>(
      await employee.request.post(`${api}/growth/me/roadmap`, { headers: employeeHeaders }),
    );
    await readerPage.reload();
    await expect(
      readerPage.getByText('This roadmap is closed.', { exact: false }).first(),
    ).toBeVisible();
    await expect(
      readerPage.getByRole('dialog', { name: 'Practice rollback', exact: true }),
    ).toBeVisible();
    await readerPage
      .getByRole('dialog')
      .getByRole('button', { name: 'Close', exact: true })
      .click();
    await readerPage.getByRole('link', { name: 'Roadmap history', exact: true }).click();
    await expect(
      readerPage.getByRole('link', { name: 'First shared roadmap', exact: true }),
    ).toBeVisible();
    await expectNoHorizontalOverflow(readerPage);
    await readerPage.screenshot({
      path: info.outputPath('shared-roadmap-history-mobile.png'),
      fullPage: true,
    });
    await readerPage.getByRole('link', { name: 'Active roadmap', exact: true }).click();
    await expect(
      readerPage.getByRole('heading', { name: 'Untitled roadmap', exact: true }),
    ).toBeVisible();
    expect(new URL(readerPage.url()).searchParams.get('roadmap')).toBe(nextPlan.id);
    await readerPage.getByRole('link', { name: 'Roadmap history', exact: true }).click();
    await readerPage.getByRole('link', { name: 'First shared roadmap', exact: true }).click();
    await readerPage.getByRole('tab', { name: 'Objectives', exact: true }).click();
    await readerPage.getByRole('link', { name: 'Practice rollback', exact: true }).click();
    await expect(
      readerPage.getByRole('dialog', { name: 'Practice rollback', exact: true }),
    ).toBeVisible();
    await panel
      .getByRole('button', { name: 'Remove Mentoring reader as Reader', exact: true })
      .click();
    const confirmation = page.getByRole('alertdialog');
    await confirmation.getByRole('button', { name: 'Remove', exact: true }).click();
    await expect(confirmation).not.toBeVisible();
    await readerPage
      .getByRole('dialog')
      .getByRole('button', { name: 'Close', exact: true })
      .click();
    await readerPage.getByRole('button', { name: 'Refresh', exact: true }).click();
    await expect(readerPage.getByRole('alert')).toContainText(
      'Access to this roadmap is no longer available.',
    );
    await expect(
      readerPage.getByText('Saved planning context shared with mentors.', { exact: true }),
    ).toHaveCount(0);
    await expect(readerPage.getByRole('tab', { name: 'Objectives', exact: true })).toHaveCount(0);
    await expectNoHorizontalOverflow(readerPage);
    expect(
      (
        await reader.request.get(
          `${api}/growth/shared-roadmaps/${subject.slug}/objectives/${objective.slug}/history`,
        )
      ).status(),
    ).toBe(404);
  } finally {
    await Promise.all(contexts.map((context) => context.close()));
    await rm(directory, { recursive: true, force: true });
  }
});
