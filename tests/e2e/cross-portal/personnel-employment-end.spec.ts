import { execFile } from 'node:child_process';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import { promisify } from 'node:util';
import type { components } from '../../../packages/api-client/src/generated/api';
import {
  browserFixtureDirectory,
  employeeOrigin,
  growthOrigin,
  hiringOrigin,
  mailOrigin,
  organizationOrigin,
  personnelOrigin,
} from '../environment';
import {
  expect,
  newAppContext,
  test,
  type APIResponse,
  type BrowserContext,
  type Locator,
} from '../fixtures';
import { openAssignedActivity, openChecklistNotices } from '../checklist-notices';
import { readMail } from '../mail';
import { recordHiringToEmployment } from '../hiring/record-hiring-workflow';
import { expectNoHorizontalOverflow } from '../layout';
import { chooseOption, expectSaved, expectScreen } from '../readiness';

const execute = promisify(execFile);

async function pick(input: Locator, value: string) {
  const id = await input.getAttribute('id');
  const trigger = input.page().locator(`[id=${JSON.stringify(id)}]`);
  await trigger.fill(value);
  await chooseOption(trigger, trigger.page().getByRole('option', { name: value, exact: true }));
}

async function read<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

async function configureHandover(
  coordinator: BrowserContext,
  api: string,
  {
    departing,
    replacement,
    menteeSlug,
  }: {
    departing: { id: string; userId: string };
    replacement: { id: string; userId: string };
    menteeSlug: string;
  },
) {
  const session = await read<components['schemas']['SessionResponse']>(
    await coordinator.request.get(hiringOrigin + '/api/session'),
  );
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const mentoring = api + '/growth/mentoring/' + menteeSlug + '/participants';
  async function changeMentor(
    userId: string,
    isAssigned: boolean,
    expectedVersion: number | string,
  ) {
    return read<components['schemas']['RoadmapParticipantSet']>(
      await coordinator.request.put(mentoring, {
        headers,
        data: { userId, kind: 'mentor', isAssigned, expectedVersion },
      }),
    );
  }

  async function createProject(name: string) {
    return read<components['schemas']['Project']>(
      await coordinator.request.post(api + '/projects', {
        headers,
        data: { name, customerAccountId: null },
      }),
    );
  }

  async function setReviewers(
    projectId: string,
    data: components['schemas']['ConfigureProjectTimeReportReviewer'],
  ) {
    return read<components['schemas']['ProjectTimeReportReviewer']>(
      await coordinator.request.put(api + '/projects/' + projectId + '/time-report-reviewer', {
        headers,
        data,
      }),
    );
  }

  const assigned = await changeMentor(departing.userId, true, 0);
  const atlas = await createProject('Atlas migration');
  const beacon = await createProject('Beacon rollout');
  await setReviewers(atlas.id, { personId: departing.id, expectedPersonId: null });
  await setReviewers(beacon.id, {
    personId: replacement.id,
    substitutePersonId: departing.id,
    expectedPersonId: null,
  });

  return async function reassign() {
    const replaced = await changeMentor(replacement.userId, true, assigned.version);
    await changeMentor(departing.userId, false, replaced.version);
    await setReviewers(atlas.id, { personId: replacement.id, expectedPersonId: departing.id });
    await setReviewers(beacon.id, {
      personId: replacement.id,
      substitutePersonId: null,
      expectedPersonId: replacement.id,
      expectedSubstitutePersonId: departing.id,
    });
  };
}

test('Responsible HR records departure, assigns offboarding work and closes the checklist', async ({
  browser,
}, testInfo) => {
  test.setTimeout(350_000);
  const directory = browserFixtureDirectory('personnel-employment-end');
  const contexts: BrowserContext[] = [];
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'hiring',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Departure review ${Date.now()}`,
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
    for (const role of ['owner', 'reader', 'outsider', 'maintainer']) {
      contexts.push(
        await newAppContext(browser, {
          storageState: ready.sessions[role].path,
          viewport: { width: 1440, height: 960 },
        }),
      );
    }
    const [hr, assessor, approver, departing] = contexts;
    const slug = ready.organizationSlug;
    const root = `/organizations/${slug}`;
    const api = `${hiringOrigin}/api${root}`;
    const people = await read<components['schemas']['PersonSummary'][]>(
      await hr.request.get(api + '/personnel/people'),
    );
    const name = 'Review Alex Mentor';
    const personSlug = people.find((person) => person.displayName === name)!.slug;
    const firstDay = '2025-01-13';
    await recordHiringToEmployment({
      recruiter: hr,
      assessor,
      approver,
      personnel: hr,
      organizationSlug: slug,
      personSlug,
      joiningOn: firstDay,
      assessorId: ready.sessions.reader.userId,
      approverId: ready.sessions.outsider.userId,
    });

    const page = await hr.newPage();
    const profileUrl = `${personnelOrigin}${root}/people/${personSlug}`;
    const employmentUrl = profileUrl + '?tab=employment';
    const heading = page.getByRole('heading', { name, exact: true });
    await page.goto(employmentUrl);
    const employment = page.getByRole('region', { name: 'Employment', exact: true });
    await expectScreen(page, employmentUrl, employment);
    const account = page.getByText('Registered · Application account linked', { exact: true });
    await expect(account).toBeVisible();
    await employment.getByRole('button', { name: 'Record employment end', exact: true }).click();

    const editor = page.getByRole('dialog', { name: 'Record employment end', exact: true });
    const day = editor.getByLabel('Last day of employment', { exact: true });
    const save = editor.getByRole('button', { name: 'Save employment end', exact: true });
    await day.fill('2025-01-12');
    await pick(
      editor.getByRole('combobox', { name: 'Departure reason', exact: true }),
      'Resignation',
    );
    await editor
      .getByLabel('Private HR note (optional)', { exact: true })
      .fill('Notice received in writing');
    await expect(save).toBeDisabled();
    await day.fill('2025-02-14');
    await expect(save).toBeEnabled();
    await page.screenshot({
      path: testInfo.outputPath('employment-end-form.png'),
      animations: 'disabled',
    });
    await save.click();
    await expectSaved(employment);
    await expect(employment.getByText('Feb 14, 2025', { exact: true })).toBeVisible();
    await expect(
      employment.getByRole('button', { name: 'Record employment end', exact: true }),
    ).toHaveCount(0);
    await expect(account).toBeVisible();
    await page.screenshot({
      path: testInfo.outputPath('employment-period.png'),
      animations: 'disabled',
    });

    const updated = await read<components['schemas']['PersonDetail']>(
      await hr.request.get(api + '/personnel/people/' + personSlug),
    );
    expect(updated.linkedAccount?.userId).toBe(ready.sessions.maintainer.userId);
    expect(updated.linkedAccount?.isActive).toBe(true);
    const currentPeople = await read<components['schemas']['PersonSummary'][]>(
      await hr.request.get(api + '/personnel/people'),
    );
    const menteeName = 'Review Morgan Engineer';
    const mentee = currentPeople.find((item) => item.displayName === menteeName)!;
    const replacement = currentPeople.find((item) => item.displayName === 'Developer interviewer')!;
    const reassignHandover = await configureHandover(hr, api, {
      departing: { id: updated.id, userId: ready.sessions.maintainer.userId },
      replacement: { id: replacement.id, userId: ready.sessions.reader.userId },
      menteeSlug: mentee.slug,
    });

    await page.getByRole('tab', { name: 'History', exact: true }).click();
    await expectScreen(page, profileUrl + '?tab=history', heading);
    const event = page.getByRole('heading', { name: 'Employment end recorded', exact: true });
    await expect(event).toBeVisible();
    await expect(page.getByText('Notice received in writing', { exact: true })).toBeVisible();
    const readerHistory = await read<components['schemas']['PersonHistoryEntry'][]>(
      await assessor.request.get(api + '/personnel/people/' + personSlug + '/history'),
    );
    const publicDeparture = readerHistory.find(
      (entry) => entry.action === 'employment.end-recorded',
    )?.details;
    expect(publicDeparture).toMatchObject({
      endOn: '2025-02-14',
      reason: null,
      departureReason: null,
    });
    await page.screenshot({
      path: testInfo.outputPath('employment-end-history.png'),
      animations: 'disabled',
    });
    const presetUrl = `${personnelOrigin}${root}/offboarding/presets`;
    await page.goto(presetUrl);
    await expectScreen(
      page,
      presetUrl,
      page.getByRole('heading', { name: 'Offboarding presets', exact: true }),
    );
    await page.getByRole('button', { name: 'New offboarding preset', exact: true }).click();
    const preset = page.getByRole('dialog', { name: 'New offboarding preset', exact: true });
    await preset.getByLabel('Preset name', { exact: true }).fill('Engineering departure');
    await pick(
      preset.getByRole('combobox', { name: 'Departure reason', exact: true }),
      'Resignation',
    );
    await preset.getByLabel('Activity', { exact: true }).fill('Return laptop');
    await preset.getByLabel('Working days from the last day', { exact: true }).fill('1');
    await preset.getByRole('button', { name: 'Save preset', exact: true }).click();
    await expectSaved(page);

    await page.goto(employmentUrl);
    await expectScreen(page, employmentUrl, employment);
    await employment.getByRole('button', { name: 'Open offboarding', exact: true }).click();
    await pick(
      page.getByRole('combobox', { name: 'Preset', exact: true }),
      'Engineering departure (suggested)',
    );
    await page.screenshot({
      path: testInfo.outputPath('offboarding-suggested-preset.png'),
      animations: 'disabled',
    });
    await page.getByRole('button', { name: 'Create offboarding draft', exact: true }).click();
    const activities = page.getByRole('table', { name: 'Offboarding activities', exact: true });
    await expect(activities.getByRole('cell', { name: 'Feb 17, 2025', exact: true })).toBeVisible();
    await page.getByRole('button', { name: 'Edit checklist', exact: true }).click();
    const checklist = page.getByRole('dialog', { name: 'Edit checklist', exact: true });
    const assignee = await read<components['schemas']['SessionResponse']>(
      await assessor.request.get(hiringOrigin + '/api/session'),
    );
    await pick(
      checklist.getByRole('combobox', { name: 'Assignee', exact: true }),
      assignee.user.displayName,
    );
    await checklist.getByRole('button', { name: 'Save checklist', exact: true }).click();
    await expect(checklist).toBeHidden();
    await expect(
      page.getByRole('button', { name: 'Start offboarding', exact: true }),
    ).toBeEnabled();
    await page.screenshot({
      path: testInfo.outputPath('offboarding-draft.png'),
      animations: 'disabled',
    });

    const inbox = await assessor.newPage();
    const inboxUrl = `${employeeOrigin}${root}/inbox`;
    await inbox.goto(inboxUrl);
    const pending = inbox.getByRole('region', { name: 'Pending work', exact: true });
    await expectScreen(inbox, inboxUrl, pending);
    const task = pending.getByRole('button', { name: /Return laptop/ });
    await expect(task).toHaveCount(0);
    const noticePage = await assessor.newPage();
    await noticePage.setViewportSize({ width: 390, height: 844 });
    const notificationsUrl = employeeOrigin + root + '/notifications';
    const draftNotices = await openChecklistNotices(noticePage, notificationsUrl);
    await expect(
      draftNotices.getByText('Offboarding activity assigned', { exact: true }),
    ).toHaveCount(0);

    await page.getByRole('button', { name: 'Start offboarding', exact: true }).click();
    const close = page.getByRole('button', { name: 'Close offboarding', exact: true });
    await expect(close).toBeDisabled();

    const organizationPage = await hr.newPage();
    const organizationUrl = organizationOrigin + root;
    await organizationPage.goto(organizationUrl);
    const membership = organizationPage.getByRole('tab', { name: 'Membership', exact: true });
    await expectScreen(organizationPage, organizationUrl, membership);
    await membership.click();
    const departingSession = await read<components['schemas']['SessionResponse']>(
      await departing.request.get(hiringOrigin + '/api/session'),
    );
    const member = organizationPage.locator('.member').filter({
      hasText: departingSession.user.displayName,
    });
    const schedule = member.getByRole('button', { name: 'Schedule suspension', exact: true });
    const cancel = member.getByRole('button', { name: 'Cancel suspension', exact: true });
    const suspensionEditor = organizationPage.getByRole('dialog', {
      name: 'Schedule suspension',
      exact: true,
    });
    const saveSchedule = suspensionEditor.getByRole('button', {
      name: 'Schedule suspension',
      exact: true,
    });

    async function setCutoff(cutoff: Date, screenshot?: string) {
      await schedule.click();
      await expect(suspensionEditor.getByText(/organization time zone \(UTC\)/)).toBeVisible();
      const iso = cutoff.toISOString();
      await suspensionEditor.getByLabel('Cutoff date', { exact: true }).fill(iso.slice(0, 10));
      await suspensionEditor.getByLabel('Cutoff time', { exact: true }).fill(iso.slice(11, 16));
      if (screenshot) {
        await organizationPage.screenshot({
          path: testInfo.outputPath(screenshot),
          animations: 'disabled',
        });
      }
      await saveSchedule.click();
      await expect(suspensionEditor).toBeHidden();
      await expect(cancel).toBeVisible();
    }

    await setCutoff(new Date(Date.now() + 86_400_000), 'schedule-suspension-form.png');
    await cancel.click();
    await organizationPage
      .getByRole('alertdialog', { name: 'Cancel scheduled suspension?', exact: true })
      .getByRole('button', { name: 'Cancel suspension', exact: true })
      .click();
    await expect(schedule).toBeVisible();

    // Leave at least 30 seconds to observe the saved schedule and the existing authenticated session.
    const cutoff = new Date(Math.ceil((Date.now() + 30_000) / 60_000) * 60_000);
    await setCutoff(cutoff);
    await expect(member.getByText(/Suspension scheduled for/)).toBeVisible();
    await organizationPage.screenshot({
      path: testInfo.outputPath('scheduled-suspension-membership.png'),
      animations: 'disabled',
    });
    expect((await departing.request.get(api)).status()).toBe(200);

    const access = page.getByRole('region', { name: 'Current organization access', exact: true });
    await page.reload();
    await expectScreen(page, employmentUrl, employment);
    await employment.getByRole('button', { name: 'Open offboarding', exact: true }).click();
    await expect(access.getByText('Suspension scheduled', { exact: true })).toBeVisible();
    await page.getByRole('button', { name: 'Change last day of employment', exact: true }).click();
    const dateChange = page.getByRole('dialog', {
      name: 'Change last day of employment',
      exact: true,
    });
    await dateChange.getByLabel('New date', { exact: true }).fill('2025-02-21');
    await dateChange.getByRole('button', { name: 'Save date change', exact: true }).click();
    await expect(dateChange).toBeHidden();
    await expect(
      access.getByText(/Ask an organization administrator to review the scheduled cutoff/),
    ).toBeVisible();
    const proposals = page.getByRole('region', { name: 'Proposed deadline changes', exact: true });
    const proposal = proposals.getByRole('row').filter({ hasText: 'Return laptop' });
    await expect(proposal.getByRole('cell', { name: 'Feb 17, 2025', exact: true })).toBeVisible();
    await expect(proposal.getByRole('cell', { name: 'Feb 24, 2025', exact: true })).toBeVisible();
    await expect(activities.getByRole('cell', { name: 'Feb 17, 2025', exact: true })).toBeVisible();
    await page.screenshot({
      path: testInfo.outputPath('offboarding-date-proposal.png'),
      animations: 'disabled',
    });
    await proposals.getByRole('button', { name: 'Apply proposed deadlines', exact: true }).click();
    await expect(activities.getByRole('cell', { name: 'Feb 24, 2025', exact: true })).toBeVisible();
    await expect(proposals).toHaveCount(0);

    await expect
      .poll(async () => (await departing.request.get(api)).status(), {
        timeout: 100_000,
        intervals: [2000, 5000],
      })
      .toBe(403);
    const afterCutoff = await read<components['schemas']['SessionResponse']>(
      await departing.request.get(hiringOrigin + '/api/session'),
    );
    expect(afterCutoff.user.id).toBe(departingSession.user.id);
    await page.reload();
    await expectScreen(page, employmentUrl, employment);
    await employment.getByRole('button', { name: 'Open offboarding', exact: true }).click();
    await expect(access.getByText('Suspended', { exact: true })).toBeVisible();
    const handover = page.getByRole('region', {
      name: 'Responsibilities to hand over',
      exact: true,
    });
    await expect(handover.getByText(menteeName, { exact: true })).toBeVisible();
    await expect(
      handover
        .getByRole('listitem')
        .filter({ hasText: 'Atlas migration' })
        .getByText('Primary reviewer', { exact: true }),
    ).toBeVisible();
    await expect(
      handover
        .getByRole('listitem')
        .filter({ hasText: 'Beacon rollout' })
        .getByText('Substitute reviewer', { exact: true }),
    ).toBeVisible();
    await expect(close).toBeDisabled();
    await page.screenshot({
      path: testInfo.outputPath('offboarding-handover.png'),
      animations: 'disabled',
    });
    await reassignHandover();
    await handover.getByRole('button', { name: 'Refresh responsibilities', exact: true }).click();
    await expect(
      handover.getByText('No current mentoring or project time-report review assignments.', {
        exact: true,
      }),
    ).toBeVisible();
    await expect(access.getByText('Suspended', { exact: true })).toBeVisible();
    await page.screenshot({
      path: testInfo.outputPath('offboarding-handover-resolved.png'),
      animations: 'disabled',
    });
    await page.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(page);
    await page.setViewportSize({ width: 1440, height: 960 });

    await inbox.reload();
    await expectScreen(inbox, inboxUrl, pending);
    await expect(task).toBeVisible();
    const notices = await openChecklistNotices(noticePage, notificationsUrl);
    const card = notices.getByRole('listitem').filter({ hasText: 'Return laptop' });
    const link = card.getByRole('link', { name: 'Open assigned activity', exact: true });
    await expect(link).toBeVisible();
    const activityUrl = new URL((await link.getAttribute('href'))!, employeeOrigin).href;
    const message = await readMail(
      noticePage,
      'review-reader@example.test',
      /^Offboarding activity assigned$/,
      activityUrl,
    );
    expect(message.Text).toContain(activityUrl);
    expect(message.Text).not.toContain('Return laptop');
    expect(message.Text).not.toContain(name);
    await expectNoHorizontalOverflow(noticePage);
    await noticePage.screenshot({
      path: testInfo.outputPath('offboarding-assignee-notification-mobile.png'),
      animations: 'disabled',
    });
    const mailbox = await assessor.newPage();
    await mailbox.goto(mailOrigin);
    await mailbox.getByText('Offboarding activity assigned', { exact: true }).click();
    await expect(
      mailbox.getByText('Open your assigned activity in Umbrine:', { exact: false }).first(),
    ).toBeVisible();
    await mailbox.screenshot({
      path: testInfo.outputPath('offboarding-assignment-email.png'),
      animations: 'disabled',
    });
    await mailbox.close();
    await link.click();
    const confirm = await openAssignedActivity(noticePage, activityUrl, 'Return laptop');
    await expectNoHorizontalOverflow(noticePage);
    await noticePage.screenshot({
      path: testInfo.outputPath('offboarding-inbox.png'),
      animations: 'disabled',
    });
    await confirm.click();
    await expectSaved(noticePage);
    await expect(
      (await openChecklistNotices(noticePage, notificationsUrl)).getByText(
        'Offboarding activity assigned',
        { exact: true },
      ),
    ).toHaveCount(0);
    await noticePage.goto(activityUrl);
    await expectScreen(
      noticePage,
      activityUrl,
      noticePage.getByText('This item is no longer pending for you.', { exact: true }),
    );

    await page.reload();
    await expectScreen(page, employmentUrl, employment);
    await employment.getByRole('button', { name: 'Open offboarding', exact: true }).click();
    await close.click();
    await expect(
      page.getByRole('heading', { name: 'Offboarding closed', exact: true }),
    ).toBeVisible();
    await expect(handover).toHaveCount(0);
    await page.screenshot({
      path: testInfo.outputPath('offboarding-closed.png'),
      animations: 'disabled',
    });
    await page.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(page);
  } finally {
    await Promise.all(contexts.map((context) => context.close()));
    await rm(directory, { recursive: true, force: true });
  }
});
