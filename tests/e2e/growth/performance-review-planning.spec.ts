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
import { expect, newAppContext, test, type APIResponse, type BrowserContext } from '../fixtures';
import { expectNoHorizontalOverflow } from '../layout';
import { chooseOption, expectSaved, expectScreen } from '../readiness';

type Schema = components['schemas'];
const execute = promisify(execFile);

async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

async function publishProfile(
  owner: BrowserContext,
  api: string,
  headers: Record<string, string>,
  name: string,
  skillSlug: string,
) {
  const created = await body<Schema['TargetProfileDetail']>(
    await owner.request.post(api + '/growth/target-profiles', { headers }),
  );
  const path = api + '/growth/target-profiles/' + created.slug;
  const saved = await body<Schema['TargetProfileDetail']>(
    await owner.request.put(path + '/draft', {
      headers,
      data: {
        expectedVersion: created.version,
        content: {
          name,
          description: 'Review expectations',
          sourceText: '',
          requirements: [{ skillSlug, revision: 1, levelKey: 'working' }],
        },
      },
    }),
  );
  await body(
    await owner.request.post(path + '/publish', {
      headers,
      data: { expectedVersion: saved.version },
    }),
  );
  return created.slug;
}

function addDays(date: string, count: number) {
  const value = new Date(date);
  value.setUTCDate(value.getUTCDate() + count);
  return value.toISOString().slice(0, 10);
}

test('Assigned HR resolves career-level cadence and adjusts a batch of meeting dates @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(180000);
  const directory = browserFixtureDirectory('review-meeting-planning');
  const contexts: BrowserContext[] = [];
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Review planning ${Date.now().toString(36)}`,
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
    for (const role of ['owner', 'reader'])
      contexts.push(
        await newAppContext(browser, {
          storageState: ready.sessions[role].path,
          viewport: { width: 1440, height: 1000 },
        }),
      );
    const [owner, assigned] = contexts;
    const org = `/organizations/${ready.organizationSlug}`;
    const url = growthOrigin + org + '/performance-reviews';
    const api = growthOrigin + '/api' + org;
    const session = await body<{ csrfToken: string }>(
      await owner.request.get(growthOrigin + '/api/session'),
    );
    const headers = { 'X-CSRF-TOKEN': session.csrfToken };
    const hrUserId = ready.sessions.reader.userId;
    await body(
      await owner.request.put(`${api}/business-grants/${hrUserId}`, {
        headers,
        data: { permission: 'growth.review.prepare', isGranted: true, expectedVersion: 0 },
      }),
    );

    const skill = await body<Schema['SkillDetail']>(
      await owner.request.post(api + '/growth/skills', { headers }),
    );
    const skillPath = api + '/growth/skills/' + skill.slug;
    const rubric = await body<Schema['SkillDetail']>(
      await owner.request.put(skillPath + '/draft', {
        headers,
        data: {
          expectedVersion: skill.version,
          content: {
            name: 'Delivery practice',
            description: '',
            sourceText: '',
            levels: [
              {
                key: 'working',
                label: 'Working',
                description: '',
                includesLowerLevels: true,
                lowerLevelExceptions: '',
                points: [{ key: 'operate', description: 'Operate a service', requiredXp: null }],
              },
            ],
          },
        },
      }),
    );
    await body(
      await owner.request.post(skillPath + '/publish', {
        headers,
        data: { expectedVersion: rubric.version },
      }),
    );
    const engineering = await publishProfile(owner, api, headers, 'Engineering', skill.slug);
    const architecture = await publishProfile(owner, api, headers, 'Architecture', skill.slug);
    const alex = 'Review Alex Mentor';
    const morgan = 'Review Morgan Engineer';
    const people = await body<Schema['PersonSummary'][]>(
      await owner.request.get(api + '/personnel/people'),
    );
    for (const name of [alex, morgan]) {
      const slug = people.find((person) => person.displayName === name)!.slug;
      const path = api + '/personnel/people/' + slug;
      const person = await body<Schema['PersonDetail']>(await owner.request.get(path));
      const assignedPerson = await body<Schema['PersonDetail']>(
        await owner.request.put(path + '/responsible-hr', {
          headers,
          data: { userId: hrUserId, isAssigned: true, expectedVersion: person.version },
        }),
      );
      const roles =
        name === alex
          ? [
              { slug: engineering, level: 'Junior' },
              { slug: architecture, level: 'Senior' },
            ]
          : [{ slug: architecture, level: 'Senior' }];
      let version = assignedPerson.version;
      for (const role of roles) {
        const result = await body<Schema['PersonJobProfileAssignments']>(
          await owner.request.post(path + '/job-profiles', {
            headers,
            data: {
              expectedVersion: version,
              profileSlug: role.slug,
              revision: 1,
              jobTitle: 'Engineer',
              careerLevel: role.level,
              startsOn: '2026-01-01',
              endsOn: null,
              reason: 'Record current assignment',
            },
          }),
        );
        version = result.version;
      }
    }

    const adminPage = await owner.newPage();
    await adminPage.goto(url);
    const adminSchedule = adminPage.getByRole('tab', { name: 'Schedule', exact: true });
    await expectScreen(adminPage, url, adminSchedule);
    await adminSchedule.click();
    await adminPage.getByRole('button', { name: 'Recurrence settings', exact: true }).click();
    const settings = adminPage.getByRole('dialog', { name: 'Recurrence settings', exact: true });
    await expect(
      settings.getByRole('checkbox', { name: 'Enable default cadence' }),
    ).not.toBeChecked();
    const add = settings.getByRole('button', { name: 'Add career-level rule', exact: true });
    await add.click();
    await settings
      .getByRole('textbox', { name: 'Career level', exact: true })
      .last()
      .fill('Junior');
    await settings
      .getByRole('spinbutton', { name: 'Review interval (months)', exact: true })
      .last()
      .fill('6');
    await add.click();
    await settings
      .getByRole('textbox', { name: 'Career level', exact: true })
      .last()
      .fill('Senior');
    await settings.getByRole('checkbox', { name: 'Tracking only', exact: true }).last().click();
    await adminPage.screenshot({ path: info.outputPath('career-level-rules.png') });
    await settings.getByRole('button', { name: 'Save settings', exact: true }).click();
    await expectSaved(adminPage);

    const hr = await assigned.newPage();
    await hr.goto(url);
    const scheduleTab = hr.getByRole('tab', { name: 'Schedule', exact: true });
    await expectScreen(hr, url, scheduleTab);
    await scheduleTab.click();
    const roster = hr.getByRole('table', { name: 'Review schedule', exact: true });
    await expect(roster.getByText('Choose assignment', { exact: true })).toBeVisible();
    await roster.getByRole('button', { name: alex, exact: true }).click();
    const detail = hr.getByRole('dialog', { name: alex, exact: true });
    const field = detail.getByRole('combobox', { name: 'Cadence assignment', exact: true });
    await field.fill('Engineering');
    await chooseOption(
      field,
      hr.getByRole('option', { name: 'Engineering · Junior', exact: true }),
    );
    await detail.getByRole('button', { name: 'Save cadence assignment', exact: true }).click();
    await expectSaved(detail);
    await expect(detail.getByText('Cadence uses the Junior career level.')).toBeVisible();
    await hr.screenshot({ path: info.outputPath('assigned-career-level.png') });
    await detail.getByRole('button', { name: 'Close', exact: true }).click();
    await expect(detail).toBeHidden();
    await expect(
      roster.getByRole('row', { name: new RegExp(morgan) }).getByText('Tracking only'),
    ).toBeVisible();

    for (const name of [alex, morgan])
      await roster.getByRole('checkbox', { name: `Select ${name} for planning` }).click();
    await hr.getByRole('button', { name: 'Plan selected reviews (2)', exact: true }).click();
    const planner = hr.getByRole('dialog', { name: 'Plan review meetings', exact: true });
    const start = planner.getByLabel('Range starts', { exact: true });
    await expect(start).toHaveValue(/\d{4}-\d{2}-\d{2}/);
    const today = await start.inputValue();
    const nextWeek = addDays(today, 7);
    let monday = addDays(nextWeek, (8 - new Date(nextWeek).getUTCDay()) % 7);
    if (new Date(monday).getUTCDate() > 24) monday = addDays(monday, 7);
    await start.fill(monday);
    await planner.getByLabel('Range ends', { exact: true }).fill(addDays(monday, 4));
    await planner.getByRole('spinbutton', { name: 'Meetings per day', exact: true }).fill('1');
    await planner.getByRole('button', { name: 'Preview meeting dates', exact: true }).click();
    const preview = planner.getByRole('region', { name: 'Meeting date preview', exact: true });
    const firstDate = preview.getByLabel(`Meeting date for ${alex}`, { exact: true });
    const secondDate = preview.getByLabel(`Meeting date for ${morgan}`, { exact: true });
    await expect(firstDate).toHaveValue(monday);
    await expect(secondDate).toHaveValue(addDays(monday, 1));
    const adjusted = addDays(monday, 3);
    await secondDate.fill(adjusted);
    await expectNoHorizontalOverflow(hr);
    await hr.screenshot({ path: info.outputPath('review-meeting-preview.png') });
    await preview.getByRole('button', { name: 'Save meeting dates', exact: true }).click();
    await expectSaved(hr);

    const calendar = hr.getByRole('region', { name: 'Review meeting calendar', exact: true });
    const grid = calendar.locator('.grid.grid-cols-7').last();
    for (const [name, date] of [
      [alex, monday],
      [morgan, adjusted],
    ])
      await expect(
        grid.locator(`div:has(> time[datetime="${date}"])`).getByText(name, { exact: true }),
      ).toBeVisible();
    await expectNoHorizontalOverflow(hr);
    await hr.screenshot({ path: info.outputPath('planned-review-calendar.png') });
    await hr.setViewportSize({ width: 390, height: 844 });
    await expect(calendar.getByRole('listitem').filter({ hasText: morgan })).toBeVisible();
    await expectNoHorizontalOverflow(hr);
    await hr.screenshot({ path: info.outputPath('planned-review-agenda.png') });
    await hr.setViewportSize({ width: 1440, height: 1000 });
    await hr.reload();
    const calendarToggle = hr.getByRole('button', { name: 'Review meeting calendar', exact: true });
    await expectScreen(hr, url + '?section=schedule', calendarToggle);
    // The schedule shows the saved dates even when the booked month is later than the current calendar month.
    await expect(roster.getByRole('row', { name: new RegExp(morgan) })).toContainText(
      new Intl.DateTimeFormat('en-US', { dateStyle: 'medium', timeZone: 'UTC' }).format(
        new Date(adjusted),
      ),
    );
  } finally {
    await Promise.all(contexts.map((context) => context.close()));
    await rm(directory, { recursive: true, force: true });
  }
});
