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
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { chooseOption, expectSaved, expectScreen } from '../readiness';
import { fundOrganization } from '../workforce';

type Schema = components['schemas'];
const execute = promisify(execFile);

async function read<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

async function pick(input: Locator, value: string, exact = true) {
  // Base UI hides the other inputs from the accessibility tree while the popup is open.
  const id = await input.getAttribute('id');
  const trigger = input.page().locator(`[id=${JSON.stringify(id)}]`);
  await trigger.fill(value);
  await chooseOption(trigger, trigger.page().getByRole('option', { name: value, exact }));
}

test('Confirmed hire becomes a Personnel checklist with assigned Inbox work and HR closure', async ({
  browser,
}, testInfo) => {
  test.setTimeout(350_000);
  const directory = browserFixtureDirectory('personnel-onboarding');
  const contexts: BrowserContext[] = [];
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
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Onboarding ${Date.now()}`,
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
    const [hr, assessor, approver, it] = contexts;
    const slug = ready.organizationSlug;
    const root = `/organizations/${slug}`;
    const api = `${hiringOrigin}/api${root}`;
    const session = await read<Schema['SessionResponse']>(
      await hr.request.get(hiringOrigin + '/api/session'),
    );
    const personnelOnly = await newAppContext(browser);
    contexts.push(personnelOnly);
    const personnelRegistration = await personnelOnly.newPage();
    const username = `hire-intake-hr-${Date.now()}`;
    const email = `${username}@example.test`;
    const invite = await read<Schema['CreatedInvitation']>(
      await hr.request.post(api + '/invitations', {
        headers: { 'X-CSRF-TOKEN': session.csrfToken },
        data: { email },
      }),
    );
    await personnelRegistration.goto(organizationOrigin + '/invitations/' + invite.token);
    await register(personnelRegistration, username, email, { first: 'Intake', last: 'Partner' });
    await personnelRegistration
      .getByRole('button', { name: 'Accept invitation', exact: true })
      .click();
    await expect(
      personnelRegistration.getByRole('link', { name: 'Open organization', exact: true }),
    ).toBeVisible();
    const personnelSession = await read<Schema['SessionResponse']>(
      await personnelRegistration.request.get(organizationOrigin + '/api/session'),
    );
    await expect(
      await hr.request.put(api + '/business-grants/' + personnelSession.user.id, {
        headers: { 'X-CSRF-TOKEN': session.csrfToken },
        data: { permission: 'personnel.people.manage', isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
    await personnelRegistration.close();
    const date = new Date();
    date.setUTCDate(date.getUTCDate() + 7);
    while (date.getUTCDay() !== 1) date.setUTCDate(date.getUTCDate() + 1);
    const joiningOn = date.toISOString().slice(0, 10);
    const employee = 'Riley Morgan';
    let onboardingPath = '';

    const probationUrl = await recordHiringToEmployment({
      recruiter: hr,
      assessor,
      approver,
      personnel: personnelOnly,
      verifyScopedRecovery: true,
      organizationSlug: slug,
      candidateName: employee,
      joiningOn,
      assessorId: ready.sessions.reader.userId,
      approverId: ready.sessions.outsider.userId,
      onOnboardingHandoff: async (page, link) => {
        onboardingPath = new URL((await link.getAttribute('href'))!, personnelOrigin).toString();
        await page.screenshot({
          path: testInfo.outputPath('onboarding-hiring-handoff.png'),
          animations: 'disabled',
        });
      },
    });
    const personSlug = new URL(probationUrl).searchParams.get('person')!;
    const personPath = `${api}/personnel/people/${personSlug}`;
    const person = await read<Schema['PersonDetail']>(await hr.request.get(personPath));
    expect(person.linkedAccount).toBeNull();
    const page = await hr.newPage();
    const personHeading = page.getByRole('heading', { name: employee, exact: true });
    await page.goto(onboardingPath);
    await expectScreen(page, onboardingPath, personHeading);
    const tab = page.getByRole('tabpanel', { name: 'Onboarding', exact: true });
    await tab.getByRole('link', { name: 'Open Responsible HR', exact: true }).click();
    const hrUrl = `${personnelOrigin}${root}/people/${personSlug}?tab=responsible-hr`;
    const responsibility = page.getByRole('region', { name: 'Responsible HR', exact: true });
    await expectScreen(page, hrUrl, responsibility);
    await responsibility
      .getByRole('button', { name: 'Assign responsible HR', exact: true })
      .click();
    const assignment = page.getByRole('dialog', { name: 'Assign responsible HR', exact: true });
    await pick(
      assignment.getByRole('combobox', { name: 'Responsible HR member', exact: true }),
      session.user.displayName,
      false,
    );
    await assignment.getByRole('button', { name: 'Assign responsible HR', exact: true }).click();
    await expect(responsibility.getByRole('status')).toContainText('HR responsibility updated.');

    const presetsUrl = personnelOrigin + root + '/onboarding/presets';
    await page.goto(presetsUrl);
    await expectScreen(
      page,
      presetsUrl,
      page.getByRole('heading', { name: 'Onboarding presets', exact: true }),
    );
    await page.getByRole('button', { name: 'New onboarding preset', exact: true }).click();
    const preset = page.getByRole('dialog', { name: 'New onboarding preset', exact: true });
    await preset.getByLabel('Preset name', { exact: true }).fill('Engineering starter');
    await preset.getByLabel('Activity', { exact: true }).fill('Prepare external account');
    await preset.getByLabel('Working days from joining', { exact: true }).fill('-1');
    await preset.getByRole('button', { name: 'Add activity', exact: true }).click();
    await preset.getByLabel('Activity', { exact: true }).nth(1).fill('Assign direct manager');
    await pick(
      preset.getByRole('combobox', { name: 'Completion', exact: true }).nth(1),
      'Manager on joining date',
    );
    await preset.getByRole('button', { name: 'Save preset', exact: true }).click();
    await expectSaved(page);
    await expect(
      page.getByRole('heading', { name: 'Engineering starter', exact: true }),
    ).toBeVisible();

    await page.goto(onboardingPath);
    await expectScreen(page, onboardingPath, personHeading);
    await expect(
      page.getByText('Registered · No application account linked', { exact: true }),
    ).toBeVisible();
    await pick(tab.getByRole('combobox', { name: 'Preset', exact: true }), 'Engineering starter');
    await tab.getByRole('button', { name: 'Create onboarding draft', exact: true }).click();
    await expectSaved(tab);
    const start = tab.getByRole('button', { name: 'Start onboarding', exact: true });
    await expect(start).toBeDisabled();
    await tab.getByRole('button', { name: 'Edit checklist', exact: true }).click();
    const checklist = page.getByRole('dialog', { name: 'Edit checklist', exact: true });
    await fundOrganization(browser, slug);
    const openAssistant = checklist.getByRole('button', { name: 'Draft with AI', exact: true });
    const assistant = checklist.getByRole('region', { name: 'Draft with AI', exact: true });
    const instructions = assistant.getByLabel('Drafting instructions', { exact: true });
    await openAssistant.click();
    await instructions.fill('Suggest a first-week planning task');
    await openAssistant.click();
    await expect(assistant).toBeHidden();
    await openAssistant.click();
    await expect(instructions).toHaveValue('Suggest a first-week planning task');
    await assistant.getByRole('button', { name: 'Generate suggestions', exact: true }).click();
    await expect(assistant.getByText('Prepare first-week agenda', { exact: true })).toBeVisible();
    await expect(
      checklist.getByRole('button', { name: 'Save checklist', exact: true }),
    ).toBeDisabled();
    await checklist.getByRole('button', { name: 'Close', exact: true }).click();
    await expect(checklist).toBeHidden();
    await tab.getByRole('button', { name: 'Edit checklist', exact: true }).click();
    await openAssistant.click();
    await expect(assistant.getByText('Prepare first-week agenda', { exact: true })).toBeVisible();
    await instructions.fill('Make it a shared agenda');
    await assistant.getByRole('button', { name: 'Refine suggestions', exact: true }).click();
    await expect(
      assistant.getByText('Prepare shared first-week agenda', { exact: true }),
    ).toBeVisible();
    await page.screenshot({
      path: testInfo.outputPath('checklist-ai-suggestions.png'),
      animations: 'disabled',
    });
    await assistant.getByRole('button', { name: 'Add suggestions to draft', exact: true }).click();
    await openAssistant.click();
    const adopted = 'Share a first-week agenda with IT';
    const title = checklist.getByLabel('Activity', { exact: true }).nth(2);
    await expect(title).toHaveValue('Prepare shared first-week agenda');
    await title.fill(adopted);
    const itId = ready.sessions.maintainer.userId;
    const agenda = await read<Schema['ChecklistWorkspace']>(
      await hr.request.get(`${personPath}/onboarding`),
    );
    const itName = agenda.members.find((member) => member.userId === itId)!.name;
    const hrName = agenda.members.find((member) => member.userId === session.user.id)!.name;
    await pick(checklist.getByRole('combobox', { name: 'Assignee', exact: true }).nth(0), itName);
    await pick(checklist.getByRole('combobox', { name: 'Assignee', exact: true }).nth(1), hrName);
    await pick(checklist.getByRole('combobox', { name: 'Assignee', exact: true }).nth(2), hrName);
    await checklist
      .getByRole('button', { name: 'Save checklist', exact: true })
      .scrollIntoViewIfNeeded();
    await page.screenshot({
      path: testInfo.outputPath('checklist-ai-edited-activity.png'),
      animations: 'disabled',
    });
    await checklist.getByRole('button', { name: 'Save checklist', exact: true }).click();
    await expect(checklist).toBeHidden();
    await expectSaved(tab);
    await expect(start).toBeEnabled();
    await page.screenshot({
      path: testInfo.outputPath('onboarding-draft-checklist.png'),
      animations: 'disabled',
    });

    // A background refresh must not let an older editor overwrite another coordinator's save.
    const beforeConcurrentEdit = await read<Schema['ChecklistWorkspace']>(
      await hr.request.get(`${personPath}/onboarding`),
    );
    await tab.getByRole('button', { name: 'Edit checklist', exact: true }).click();
    const localTitle = checklist.getByLabel('Activity', { exact: true }).nth(0);
    await localTitle.fill('Unsaved local account preparation');
    const concurrentActivities = beforeConcurrentEdit.case!.activities.map((activity, index) => ({
      id: activity.id,
      title: index === 1 ? 'Assign direct manager (reviewed)' : activity.title,
      kind: activity.kind,
      dueOn: activity.dueOn,
      assigneeId: activity.assigneeId,
    }));
    await read<Schema['ChecklistWorkspace']>(
      await hr.request.put(`${personPath}/onboarding`, {
        headers: { 'X-CSRF-TOKEN': session.csrfToken },
        data: {
          expectedVersion: beforeConcurrentEdit.case!.version,
          activities: concurrentActivities,
        },
      }),
    );
    await Promise.all([
      page.waitForResponse(
        (response) =>
          response.request().method() === 'GET' &&
          response.url().includes(`/people/${personSlug}/onboarding?periodId=`),
      ),
      page.evaluate(() => window.dispatchEvent(new Event('visibilitychange'))),
    ]);
    const rejectedSave = page.waitForResponse(
      (response) => response.request().method() === 'PUT' && response.url().includes('/onboarding'),
    );
    await checklist.getByRole('button', { name: 'Save checklist', exact: true }).click();
    expect((await rejectedSave).status()).toBe(409);
    await expect(localTitle).toHaveValue('Unsaved local account preparation');
    const retained = await read<Schema['ChecklistWorkspace']>(
      await hr.request.get(`${personPath}/onboarding`),
    );
    expect(retained.case!.activities.map((activity) => activity.title)).toEqual(
      concurrentActivities.map((activity) => activity.title),
    );
    await checklist.getByRole('button', { name: 'Close', exact: true }).click();
    await page
      .getByRole('alertdialog')
      .getByRole('button', { name: 'Leave page', exact: true })
      .click();
    await expect(checklist).toBeHidden();

    const itPage = await it.newPage();
    const inboxUrl = employeeOrigin + root + '/inbox';
    const noticePage = await it.newPage();
    const notificationsUrl = employeeOrigin + root + '/notifications';
    const draftNotices = await openChecklistNotices(noticePage, notificationsUrl);
    await expect(
      draftNotices.getByText('Onboarding activity assigned', { exact: true }),
    ).toHaveCount(0);
    const task = itPage.getByRole('button', { name: /Prepare external account/ });
    await itPage.goto(inboxUrl);
    await expectScreen(
      itPage,
      inboxUrl,
      itPage.getByRole('heading', { name: 'Inbox', exact: true }),
    );
    await expect(itPage.getByRole('region', { name: 'Pending work', exact: true })).toBeVisible();
    await expect(task).toHaveCount(0);
    const adoptedTask = itPage.getByRole('button', { name: new RegExp(adopted) });
    await expect(adoptedTask).toHaveCount(0);
    await start.click();
    await expect(tab.getByText('Active', { exact: true })).toBeVisible();
    await expectSaved(tab);
    const adoptedRow = tab.getByRole('row').filter({ hasText: adopted });
    await expect(adoptedRow.getByRole('cell', { name: hrName, exact: true })).toBeVisible();
    await tab.getByRole('button', { name: 'Reassign an activity', exact: true }).click();
    const reassignment = page.getByRole('dialog', { name: 'Reassign an activity', exact: true });
    await pick(reassignment.getByRole('combobox', { name: 'Activity', exact: true }), adopted);
    await pick(reassignment.getByRole('combobox', { name: 'Assignee', exact: true }), itName);

    // Another coordinator moves the case while this panel is open: the first save conflicts, and
    // the retained selection waits for the coordinator to review the refreshed case before it can
    // be saved against the newer version.
    const beforeAdjustment = await read<Schema['ChecklistWorkspace']>(
      await hr.request.get(`${personPath}/onboarding`),
    );
    const adoptedActivity = beforeAdjustment.case!.activities.find(
      (activity) => activity.title === adopted,
    )!;
    const adjustedDue = new Date(`${adoptedActivity.dueOn}T00:00:00Z`);
    adjustedDue.setUTCDate(adjustedDue.getUTCDate() + 1);
    await read<Schema['ChecklistWorkspace']>(
      await hr.request.post(`${personPath}/onboarding/deadlines/adjust`, {
        headers: { 'X-CSRF-TOKEN': session.csrfToken },
        data: {
          expectedVersion: beforeAdjustment.case!.version,
          activityId: adoptedActivity.id,
          dueOn: adjustedDue.toISOString().slice(0, 10),
        },
      }),
    );
    const saveAssignment = reassignment.getByRole('button', {
      name: 'Save assignment',
      exact: true,
    });
    const staleAssignment = page.waitForResponse(
      (response) =>
        response.request().method() === 'POST' && response.url().includes('/activities/reassign'),
    );
    const refreshedWorkspace = page.waitForResponse(
      (response) =>
        response.request().method() === 'GET' &&
        response.url().includes(`/people/${personSlug}/onboarding?periodId=`),
    );
    await saveAssignment.click();
    expect((await staleAssignment).status()).toBe(409);
    await refreshedWorkspace;
    await expect(reassignment).toBeVisible();
    const changedCase = reassignment
      .getByRole('alert')
      .filter({ hasText: 'This checklist changed while you were editing' });
    await expect(changedCase).toContainText('Current assignee');
    await expect(changedCase).toContainText(hrName);
    await expect(changedCase).toContainText('Your new assignee');
    await expect(changedCase).toContainText(itName);
    await expect(saveAssignment).toBeDisabled();
    await changedCase.getByRole('button', { name: 'Continue with my change', exact: true }).click();
    await expect(changedCase).toBeHidden();
    await expect(saveAssignment).toBeEnabled();
    await saveAssignment.click();
    await expect(reassignment).toBeHidden();
    await expect(adoptedRow.getByRole('cell', { name: itName, exact: true })).toBeVisible();

    const revisedJoining = new Date(`${joiningOn}T00:00:00Z`);
    revisedJoining.setUTCDate(revisedJoining.getUTCDate() + 7);
    await tab.getByRole('button', { name: 'Change joining date', exact: true }).click();
    const change = page.getByRole('dialog', { name: 'Change joining date', exact: true });
    await change
      .getByLabel('New date', { exact: true })
      .fill(revisedJoining.toISOString().slice(0, 10));

    // A peer's deadline override lands while the typed joining date is open: the stale save is
    // refused, and the typed date is saved only after the coordinator reviews the newer case.
    const beforeDateChange = await read<Schema['ChecklistWorkspace']>(
      await hr.request.get(`${personPath}/onboarding`),
    );
    const peerAdjusted = beforeDateChange.case!.activities.find(
      (activity) => activity.title === adopted,
    )!;
    const peerDue = new Date(`${peerAdjusted.dueOn}T00:00:00Z`);
    peerDue.setUTCDate(peerDue.getUTCDate() + 1);
    await read<Schema['ChecklistWorkspace']>(
      await hr.request.post(`${personPath}/onboarding/deadlines/adjust`, {
        headers: { 'X-CSRF-TOKEN': session.csrfToken },
        data: {
          expectedVersion: beforeDateChange.case!.version,
          activityId: peerAdjusted.id,
          dueOn: peerDue.toISOString().slice(0, 10),
        },
      }),
    );
    const saveDate = change.getByRole('button', { name: 'Save date change', exact: true });
    const staleDate = page.waitForResponse(
      (response) =>
        response.request().method() === 'POST' && response.url().includes('/onboarding/date'),
    );
    const refreshedDates = page.waitForResponse(
      (response) =>
        response.request().method() === 'GET' &&
        response.url().includes(`/people/${personSlug}/onboarding?periodId=`),
    );
    await saveDate.click();
    expect((await staleDate).status()).toBe(409);
    await refreshedDates;
    const changedDates = change
      .getByRole('alert')
      .filter({ hasText: 'This checklist changed while you were editing' });
    await expect(changedDates).toContainText('Your new date');
    await expect(saveDate).toBeDisabled();
    await expect(change.getByLabel('New date', { exact: true })).toHaveValue(
      revisedJoining.toISOString().slice(0, 10),
    );
    await changedDates
      .getByRole('button', { name: 'Continue with my change', exact: true })
      .click();
    await expect(changedDates).toBeHidden();
    await saveDate.click();
    await expect(change).toBeHidden();
    const dates = tab.getByRole('region', { name: 'Proposed deadline changes', exact: true });
    await expect(
      dates.getByRole('row').filter({ hasText: 'Prepare external account' }),
    ).toBeVisible();
    await page.screenshot({
      path: testInfo.outputPath('onboarding-date-proposal.png'),
      animations: 'disabled',
    });
    await dates.getByRole('button', { name: 'Apply proposed deadlines', exact: true }).click();
    await expect(dates).toHaveCount(0);
    await expect(tab.getByRole('button', { name: 'Close onboarding', exact: true })).toBeDisabled();
    await itPage.reload();
    await expectScreen(
      itPage,
      inboxUrl,
      itPage.getByRole('heading', { name: 'Inbox', exact: true }),
    );
    const notices = await openChecklistNotices(noticePage, notificationsUrl);
    const card = notices.getByRole('listitem').filter({ hasText: 'Prepare external account' });
    const link = card.getByRole('link', { name: 'Open assigned activity', exact: true });
    await expect(link).toBeVisible();
    const activityUrl = new URL((await link.getAttribute('href'))!, employeeOrigin).href;
    const message = await readMail(
      noticePage,
      'review-maintainer@example.test',
      /^Onboarding activity assigned$/,
      activityUrl,
    );
    expect(message.Text).toContain(activityUrl);
    expect(message.Text).not.toContain('Prepare external account');
    expect(message.Text).not.toContain(employee);
    await noticePage.screenshot({
      path: testInfo.outputPath('onboarding-assignee-notification.png'),
      animations: 'disabled',
    });
    await card.getByRole('button', { name: 'Mark as read', exact: true }).click();
    await expect(card.getByText('Read', { exact: true })).toBeVisible();
    await link.click();
    const focusedConfirm = await openAssignedActivity(
      noticePage,
      activityUrl,
      'Prepare external account',
    );
    await noticePage.screenshot({
      path: testInfo.outputPath('onboarding-assignee-inbox.png'),
      animations: 'disabled',
    });
    await focusedConfirm.click();
    await expectSaved(noticePage);
    const afterConfirmation = await openChecklistNotices(noticePage, notificationsUrl);
    await expect(
      afterConfirmation.getByRole('heading', { name: 'Prepare external account', exact: true }),
    ).toHaveCount(0);
    await itPage.reload();
    await expectScreen(itPage, inboxUrl, adoptedTask);
    await expect(task).toHaveCount(0);
    const confirm = itPage.getByRole('button', {
      name: 'Confirm external work complete',
      exact: true,
    });
    await adoptedTask.click();
    await expect(confirm).toBeVisible();
    await confirm.click();
    await expect(adoptedTask).toHaveCount(0);

    const hrInbox = await hr.newPage();
    await hrInbox.goto(inboxUrl);
    await expectScreen(
      hrInbox,
      inboxUrl,
      hrInbox.getByRole('heading', { name: 'Inbox', exact: true }),
    );
    await hrInbox.getByRole('button', { name: /Assign direct manager/ }).click();
    await hrInbox.getByRole('link', { name: 'Open Personnel Managers', exact: true }).click();
    const managerUrl = `${personnelOrigin}${root}/people/${personSlug}?tab=managers`;
    await expectScreen(
      hrInbox,
      managerUrl,
      hrInbox.getByRole('heading', { name: employee, exact: true }),
    );
    await hrInbox.getByRole('button', { name: 'Assign direct manager', exact: true }).click();
    const manager = hrInbox.getByRole('dialog', { name: 'Assign direct manager', exact: true });
    await pick(
      manager.getByRole('combobox', { name: 'Direct manager', exact: true }),
      'Review Morgan Engineer',
      false,
    );
    await manager.getByLabel('First day', { exact: true }).fill(joiningOn);
    await manager.getByRole('button', { name: 'Save manager assignment', exact: true }).click();
    await expectSaved(hrInbox.getByRole('tabpanel', { name: 'Managers', exact: true }));
    await hrInbox.goto(inboxUrl);
    await expectScreen(
      hrInbox,
      inboxUrl,
      hrInbox.getByRole('heading', { name: 'Inbox', exact: true }),
    );
    await expect(hrInbox.getByRole('button', { name: /Assign direct manager/ })).toHaveCount(0);

    await page.reload();
    await expectScreen(page, onboardingPath, personHeading);
    const activities = tab.getByRole('table', { name: 'Onboarding activities', exact: true });
    await expect(
      activities.getByRole('row', { name: /Assign direct manager.*Completed/ }),
    ).toBeVisible();
    await expect(
      activities.getByRole('row', { name: /Prepare external account.*Completed/ }),
    ).toBeVisible();
    await tab.getByRole('button', { name: 'Close onboarding', exact: true }).click();
    await expect(tab.getByText('Closed', { exact: true })).toBeVisible();
    await expect(tab.getByText('Manager assignment satisfied', { exact: true })).toBeVisible();
    await expect(tab.getByText('External work confirmed', { exact: true })).toHaveCount(2);
    await page.screenshot({
      path: testInfo.outputPath('onboarding-closed.png'),
      animations: 'disabled',
    });

    await page.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(page);
    await page.getByRole('tab', { name: 'Onboarding', exact: true }).scrollIntoViewIfNeeded();
    await page.screenshot({
      path: testInfo.outputPath('onboarding-mobile.png'),
      animations: 'disabled',
    });
  } finally {
    await Promise.all(contexts.map((context) => context.close()));
    await rm(directory, { recursive: true, force: true });
  }
});
