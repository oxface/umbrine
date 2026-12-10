import type { components } from '../../../packages/api-client/src/generated/api';
import { employeeOrigin, organizationOrigin, projectsOrigin } from '../environment';
import {
  expect,
  newAppContext,
  test,
  type BrowserContext,
  type Locator,
  type Page,
  type TestInfo,
} from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { readMail } from '../mail';
import { createOrganization } from '../organizations';
import { chooseOption, closePopup, expectSaved, expectScreen, openPopup } from '../readiness';
import { fundOrganization } from '../workforce';

type Schema = components['schemas'];

async function getSession(page: Page) {
  const response = await page.request.get('/api/session');
  await expect(response).toBeOK();
  return (await response.json()) as Schema['SessionResponse'];
}

async function linkPerson(
  admin: Page,
  organizationApi: string,
  headers: Record<string, string>,
  displayName: string,
  userId: string,
) {
  const peopleApi = `${organizationApi}/personnel/people`;
  const created = await admin.request.post(peopleApi, {
    headers,
    data: { displayName, contactEmail: null },
  });
  await expect(created).toBeOK();
  const person = (await created.json()) as Schema['PersonDetail'];
  const personApi = `${peopleApi}/${person.slug}`;
  const applied = await admin.request.post(`${personApi}/apply`, {
    headers,
    data: { expectedVersion: person.version },
  });
  await expect(applied).toBeOK();
  const profile = (await applied.json()) as Schema['PersonDetail'];
  await expect(
    await admin.request.put(`${personApi}/account`, {
      headers,
      data: { userId, expectedVersion: profile.version },
    }),
  ).toBeOK();

  return person.id;
}

function timeFilters(page: Page) {
  return page.getByRole('region', { name: 'Filter time entries', exact: true });
}

async function chooseTimeFilter(page: Page, label: string, option: string) {
  const field = timeFilters(page).getByRole('combobox', { name: label, exact: true });
  await field.click();
  await chooseOption(field, page.getByRole('option', { name: option, exact: true }));
}

async function applyTimeRange(page: Page, from: string, to: string) {
  await chooseTimeFilter(page, 'Time span', 'Custom dates');
  const filters = timeFilters(page);
  await filters.getByLabel('From date', { exact: true }).fill(from);
  await filters.getByLabel('To date', { exact: true }).fill(to);
  await filters.getByRole('button', { name: 'Apply dates', exact: true }).click();
}

async function expectControlsAligned(...controls: Locator[]) {
  await expect
    .poll(async () => {
      const boxes = await Promise.all(controls.map((control) => control.boundingBox()));
      const centers = boxes.map((box) => (box ? box.y + box.height / 2 : Number.NaN));
      return Math.max(...centers) - Math.min(...centers);
    })
    .toBeLessThanOrEqual(2);
}

async function prepareEntry(
  reporter: Page,
  session: Schema['SessionResponse'],
  organizationApi: string,
  workDate: string,
  hours: number,
  attribution: { projectId: string; articleId: string },
  submit = false,
  approveWith?: { reviewer: Page; headers: Record<string, string> },
) {
  const month = workDate.slice(0, 7) + '-01';
  const monthApi = `${organizationApi}/time-reporting/months/${month}`;
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const created = await reporter.request.post(`${monthApi}/entries`, {
    headers,
    data: { workDate, hours, ...attribution, isProvisional: false },
  });
  await expect(created).toBeOK();
  if (submit || approveWith) {
    const entry = (await created.json()) as Schema['TimeEntry'];
    const submitted = await reporter.request.post(`${monthApi}/submit`, {
      headers,
      data: { entries: [{ entryId: entry.id, expectedVersion: entry.version }] },
    });
    await expect(submitted).toBeOK();
    if (approveWith) {
      const [updated] = (await submitted.json()) as Schema['TimeEntry'][];
      await expect(
        await approveWith.reviewer.request.post(
          `${organizationApi}/time-reporting/reviews/${entry.id}/approve`,
          { headers: approveWith.headers, data: { expectedVersion: updated.version } },
        ),
      ).toBeOK();
    }
  }
}

async function setLowWeeklyTarget(
  reviewer: Page,
  organizationApi: string,
  headers: Record<string, string>,
) {
  const url = `${organizationApi}/time-reporting/settings`;
  const response = await reviewer.request.get(url);
  await expect(response).toBeOK();
  const { settings } = (await response.json()) as Schema['TimeReportingSettingsWorkspace'];
  await expect(
    await reviewer.request.put(url, {
      headers,
      data: {
        defaultWeeklyHours: 1,
        personalTargets: settings.personalTargets,
        mappings: settings.mappings,
        deadlines: settings.deadlines,
        expectedVersion: settings.version,
      } satisfies Schema['SaveTimeReportingSettings'],
    }),
  ).toBeOK();
}

async function setAtlasOvertimeApproverInUi(
  reviewer: Page,
  slug: string,
  atlasId: string,
  testInfo: TestInfo,
) {
  const atlasSettings = `${projectsOrigin}/organizations/${slug}/projects/${atlasId}?tab=time-reporting`;
  await reviewer.goto(atlasSettings);
  await expectScreen(
    reviewer,
    atlasSettings,
    reviewer.getByRole('heading', { name: 'Overtime approver', exact: true }),
  );
  await reviewer.getByRole('button', { name: 'Change overtime approver', exact: true }).click();
  const approverEditor = reviewer.getByRole('dialog', {
    name: 'Change overtime approver',
    exact: true,
  });
  const approverField = approverEditor.getByRole('combobox', {
    name: 'Overtime approver',
    exact: true,
  });
  await approverField.click();
  await chooseOption(approverField, reviewer.getByRole('option', { name: /^Morgan Reed/ }));
  await approverEditor.getByRole('button', { name: 'Save overtime approver', exact: true }).click();
  await expect(approverEditor).toBeHidden();
  await expect(
    reviewer
      .getByRole('region', { name: 'Overtime approver', exact: true })
      .getByText('Morgan Reed', { exact: true }),
  ).toBeVisible();
  await reviewer.screenshot({
    path: testInfo.outputPath('overtime-approver-settings.png'),
    animations: 'disabled',
  });
}

async function prepareReportingScenario(
  reviewer: Page,
  reporterContext: BrowserContext,
  testInfo: TestInfo,
  overtimeApprover: 'none' | 'api' | 'ui',
  withSubstitute = false,
) {
  const stamp = Date.now();
  const today = new Date(stamp).toISOString().slice(0, 10);
  const previous = new Date(stamp);
  previous.setUTCDate(0);
  const previousWorkDate = previous.toISOString().slice(0, 10);
  await reviewer.goto('/');
  await register(reviewer, `time-reviewer-${stamp}`);
  const organizationName = `Time Reporting Studio ${stamp}`;
  const slug = await createOrganization(reviewer, organizationName);
  const organizationApi = `/api/organizations/${slug}`;
  const owner = await getSession(reviewer);
  const headers = { 'X-CSRF-TOKEN': owner.csrfToken };
  const grantVersions = new Map<string, Schema['BusinessPermissionGrant']['version']>();
  for (const permission of [
    'projects.catalogue.manage',
    'projects.assignments.manage',
    'personnel.people.manage',
    'personnel.people.link-accounts',
    'time-reporting.settings.manage',
    'time-reporting.coverage.view',
    'time-reporting.months.close',
  ]) {
    const response = await reviewer.request.put(
      `${organizationApi}/business-grants/${owner.user.id}`,
      { headers, data: { permission, isGranted: true, expectedVersion: 0 } },
    );
    await expect(response).toBeOK();
    const grant = (await response.json()) as Schema['BusinessPermissionGrant'];
    grantVersions.set(permission, grant.version);
  }

  await reviewer.getByRole('tab', { name: 'Membership', exact: true }).click();
  const reporterName = `time-reporter-${stamp}`;
  const email = `${reporterName}@example.test`;
  await reviewer.getByLabel('Recipient email').fill(email);
  await reviewer.getByRole('button', { name: 'Send invitation', exact: true }).click();
  const invitation = reviewer.getByLabel('Invitation link', { exact: true });
  await expect(invitation).toBeVisible();

  const reporter = await reporterContext.newPage();
  await reporter.goto(await invitation.inputValue());
  await register(reporter, reporterName, email);
  await expect(
    reporter.getByRole('heading', { name: `Join ${organizationName}`, exact: true }),
  ).toBeVisible();
  await reporter.getByRole('button', { name: 'Accept invitation', exact: true }).click();
  await expect(
    reporter.getByRole('link', { name: 'Open organization', exact: true }),
  ).toBeVisible();
  const employee = await getSession(reporter);

  const reviewerPersonId = await linkPerson(
    reviewer,
    organizationApi,
    headers,
    'Morgan Reed',
    owner.user.id,
  );
  const reporterPersonId = await linkPerson(
    reviewer,
    organizationApi,
    headers,
    'Riley Chen',
    employee.user.id,
  );
  const projectsApi = `${organizationApi}/projects`;
  const accountName = 'Northwind';
  const customerAccount = await reviewer.request.post(`${projectsApi}/customer-accounts`, {
    headers,
    data: { name: accountName },
  });
  await expect(customerAccount).toBeOK();
  const account = (await customerAccount.json()) as Schema['CustomerAccount'];
  const extraAttributions = new Map<string, { projectId: string; articleId: string }>();
  for (const name of ['Boreal', 'Atlas', 'Mentoring']) {
    const created = await reviewer.request.post(projectsApi, {
      headers,
      data: { name, customerAccountId: name === 'Mentoring' ? null : account.id },
    });
    await expect(created).toBeOK();
    const project = (await created.json()) as Schema['Project'];
    const projectApi = `${projectsApi}/${project.id}`;
    const articles = name === 'Atlas' ? ['Development', 'Testing'] : ['Coaching'];
    for (const articleName of articles) {
      const response = await reviewer.request.post(`${projectApi}/articles`, {
        headers,
        data: { name: articleName },
      });
      await expect(response).toBeOK();
      const article = (await response.json()) as Schema['ProjectArticle'];
      extraAttributions.set(`${name}/${articleName}`, {
        projectId: project.id,
        articleId: article.id,
      });
    }

    if (name !== 'Boreal') {
      await expect(
        await reviewer.request.post(`${projectApi}/assignments`, {
          headers,
          data: {
            personId: reporterPersonId,
            responsibility: 'Developer',
            startsOn: previousWorkDate,
            endsOn: null,
          },
        }),
      ).toBeOK();
      await expect(
        await reviewer.request.put(`${projectApi}/time-report-reviewer`, {
          headers,
          data: {
            personId: reviewerPersonId,
            expectedPersonId: null,
            substitutePersonId: withSubstitute && name === 'Atlas' ? reporterPersonId : null,
          },
        }),
      ).toBeOK();
    }
    if (name === 'Atlas') {
      await expect(
        await reviewer.request.post(`${projectApi}/assignments`, {
          headers,
          data: {
            personId: reviewerPersonId,
            responsibility: 'Coordinator',
            startsOn: previousWorkDate,
            endsOn: null,
          },
        }),
      ).toBeOK();
    }
  }

  const atlasId = extraAttributions.get('Atlas/Testing')!.projectId;
  if (overtimeApprover === 'ui') {
    await setAtlasOvertimeApproverInUi(reviewer, slug, atlasId, testInfo);
  } else if (overtimeApprover === 'api') {
    await expect(
      await reviewer.request.put(`${projectsApi}/${atlasId}/overtime-approver`, {
        headers,
        data: {
          personId: reviewerPersonId,
          expectedPersonId: null,
        } satisfies Schema['ConfigureProjectOvertimeApprover'],
      }),
    ).toBeOK();
  }

  for (const permission of ['projects.catalogue.manage', 'projects.assignments.manage']) {
    const response = await reviewer.request.put(
      `${organizationApi}/business-grants/${owner.user.id}`,
      {
        headers,
        data: { permission, isGranted: false, expectedVersion: grantVersions.get(permission)! },
      },
    );
    await expect(response).toBeOK();
    const grant = (await response.json()) as Schema['BusinessPermissionGrant'];
    grantVersions.set(permission, grant.version);
  }

  const employeeArea = `${employeeOrigin}/organizations/${slug}`;
  const projectsArea = `${projectsOrigin}/organizations/${slug}`;
  const timeReporting = `${employeeArea}/time-reporting`;
  const reviewsPath = `${projectsArea}/reviews`;
  return {
    stamp,
    today,
    previousWorkDate,
    reviewer,
    reporter,
    employee,
    owner,
    email,
    slug,
    organizationName,
    organizationApi,
    headers,
    grantVersions,
    accountName,
    extraAttributions,
    employeeArea,
    projectsArea,
    timeReporting,
    reviewsPath,
  };
}

// Match the original slow journeys' budget, including fixture setup.
test.describe.configure({ timeout: 180_000 });

function reportingTest(overtimeApprover: 'none' | 'api' | 'ui', withSubstitute = false) {
  return test.extend<{
    reporting: Awaited<ReturnType<typeof prepareReportingScenario>>;
  }>({
    reporting: async ({ page: reviewer, browser }, use, testInfo) => {
      const reporterContext = await newAppContext(browser);
      try {
        await use(
          await prepareReportingScenario(
            reviewer,
            reporterContext,
            testInfo,
            overtimeApprover,
            withSubstitute,
          ),
        );
      } finally {
        await reporterContext.close();
      }
    },
  });
}

const timeReportingTest = reportingTest('none');
const historicalOvertimeTest = reportingTest('api');
const advanceOvertimeTest = reportingTest('ui');

reportingTest('none', true)(
  'reviewers can select others’ time without selecting their own',
  async ({
    reporting: {
      reviewer,
      reporter,
      owner,
      employee,
      organizationApi,
      previousWorkDate,
      extraAttributions,
      reviewsPath,
    },
  }) => {
    const atlas = extraAttributions.get('Atlas/Testing')!;
    await prepareEntry(reviewer, owner, organizationApi, previousWorkDate, 1, atlas, true);
    await prepareEntry(reporter, employee, organizationApi, previousWorkDate, 2, atlas, true);

    await reviewer.goto(`${reviewsPath}?month=${previousWorkDate.slice(0, 7)}-01&tab=entries`);
    const records = reviewer.getByRole('table', { name: 'Project time reports', exact: true });
    const own = records.getByRole('row', { name: /Morgan Reed.*Atlas.*Submitted/ });
    await expect(own).toBeVisible();
    await reviewer.getByRole('checkbox', { name: 'Select submitted entries in view' }).check();
    await expect(
      reviewer.getByRole('button', { name: 'Approve selected (1)', exact: true }),
    ).toBeEnabled();
    await expect(own.getByRole('checkbox')).toHaveCount(0);
    await reviewer.getByRole('button', { name: 'Approve selected (1)', exact: true }).click();
    await expect(records.getByRole('row', { name: /Riley Chen.*Atlas.*Approved/ })).toBeVisible();
    await expect(
      reviewer.getByRole('status').filter({ hasText: '1 time entry approved.' }),
    ).toBeVisible();
    await expect(reviewer.getByRole('status').filter({ hasText: /select .*again/i })).toHaveCount(
      0,
    );
    await own.getByRole('button', { name: 'Atlas', exact: true }).click();
    const details = reviewer.getByRole('dialog', { name: 'Entry details', exact: true });
    await expect(details.getByRole('button', { name: 'Approve', exact: true })).toHaveCount(0);
  },
);

timeReportingTest(
  'a refetch requires the reviewer to select a changed time entry again',
  async (
    {
      reporting: {
        reviewer,
        reporter,
        employee,
        organizationApi,
        previousWorkDate,
        extraAttributions,
        reviewsPath,
      },
    },
    testInfo,
  ) => {
    const month = `${previousWorkDate.slice(0, 7)}-01`;
    const monthApi = `${organizationApi}/time-reporting/months/${month}`;
    const reviewApi = `${organizationApi}/time-reporting/reviews`;
    const headers = { 'X-CSRF-TOKEN': employee.csrfToken };
    const testing = extraAttributions.get('Atlas/Testing')!;
    await prepareEntry(reporter, employee, organizationApi, previousWorkDate, 2, testing, true);

    const draft = await reporter.request.post(`${monthApi}/entries`, {
      headers,
      data: {
        workDate: previousWorkDate,
        hours: 3,
        ...extraAttributions.get('Atlas/Development')!,
        isProvisional: true,
      },
    });
    await expect(draft).toBeOK();
    const { id, version } = (await draft.json()) as Schema['TimeEntry'];
    const submitted = await reporter.request.post(`${monthApi}/submit`, {
      headers,
      data: { entries: [{ entryId: id, expectedVersion: version }] },
    });
    await expect(submitted).toBeOK();
    const [provisional] = (await submitted.json()) as Schema['TimeEntry'][];

    const reviewUrl = `${reviewsPath}?month=${month}&tab=entries`;
    await reviewer.goto(reviewUrl);
    const records = reviewer.getByRole('table', { name: 'Project time reports', exact: true });
    await expectScreen(reviewer, reviewUrl, records);
    const unchanged = records.getByRole('row').filter({ hasText: 'Testing' });
    const changed = records.getByRole('row').filter({ hasText: 'Development' });
    await expect(changed.getByText('Provisional', { exact: true })).toBeVisible();
    await reviewer.getByRole('checkbox', { name: 'Select submitted entries in view' }).check();
    await expect(changed.getByRole('checkbox')).toBeChecked();
    await expect(unchanged.getByRole('checkbox')).toBeChecked();

    // The reporter writes a new version without taking the entry out of the submitted queue.
    const confirmation = await reporter.request.post(`${monthApi}/confirm`, {
      headers,
      data: { entries: [{ entryId: id, expectedVersion: provisional.version }] },
    });
    await expect(confirmation).toBeOK();
    const [confirmed] = (await confirmation.json()) as Schema['TimeEntry'][];
    expect(confirmed.version).not.toBe(provisional.version);

    const refreshed = reviewer.waitForResponse(
      (response) => response.url().endsWith(`${reviewApi}/${month}`) && response.ok(),
    );
    // The document's visibilitychange bubbles to TanStack Query's listener on window.
    await reviewer.evaluate(() =>
      document.dispatchEvent(new Event('visibilitychange', { bubbles: true })),
    );
    const reviewEntries = (await (await refreshed).json()) as Schema['TimeEntry'][];
    const stable = reviewEntries.find((entry) => entry.articleId === testing.articleId)!;
    await expect(changed.getByText('Confirmed', { exact: true })).toBeVisible();
    await expect(unchanged.getByRole('checkbox')).toBeChecked();
    await expect(changed.getByRole('checkbox')).not.toBeChecked();
    await expect(reviewer.getByRole('status').filter({ hasText: /select .*again/i })).toBeVisible();
    await reviewer.screenshot({ path: testInfo.outputPath('review-selection-reconfirmation.png') });

    async function approveSelected(entry: Schema['TimeEntry']) {
      const approved = reviewer.waitForResponse(
        (response) =>
          response.url().endsWith(`${reviewApi}/approve`) && response.request().method() === 'POST',
      );
      await reviewer.getByRole('button', { name: 'Approve selected (1)', exact: true }).click();
      const response = await approved;
      expect(response.request().postDataJSON()).toEqual({
        entries: [{ entryId: entry.id, expectedVersion: entry.version }],
      });
      expect(response.ok()).toBe(true);
    }

    await approveSelected(stable);
    await expect(unchanged.getByText('Approved', { exact: true })).toBeVisible();
    await expect(changed.getByText('Submitted', { exact: true })).toBeVisible();
    await expect(changed.getByRole('checkbox')).not.toBeChecked();
    await changed.getByRole('checkbox').check();
    await approveSelected(confirmed);
    await expect(changed.getByText('Approved', { exact: true })).toBeVisible();
  },
);

// The manager's current designation conflicts with their own pending request.
reportingTest('api')(
  'an overtime reassignment notice keeps its exact occurrence when marked read',
  async (
    {
      reporting: {
        reviewer,
        owner,
        today,
        organizationApi,
        headers,
        grantVersions,
        extraAttributions,
        employeeArea,
      },
    },
    info,
  ) => {
    const { projectId } = extraAttributions.get('Atlas/Testing')!;
    const grant = 'projects.catalogue.manage';
    await expect(
      await reviewer.request.put(`${organizationApi}/business-grants/${owner.user.id}`, {
        headers,
        data: { permission: grant, isGranted: true, expectedVersion: grantVersions.get(grant)! },
      }),
    ).toBeOK();
    const requestId = crypto.randomUUID();
    await expect(
      await reviewer.request.put(
        `${organizationApi}/time-reporting/overtime/advance-requests/${requestId}`,
        {
          headers,
          data: {
            projectId,
            workDate: today,
            hours: 4,
            description: 'Deployment window.',
          } satisfies Schema['RequestAdvanceOvertime'],
        },
      ),
    ).toBeOK();

    const notifications = `${organizationApi}/employee/notifications`;
    const feedResponse = reviewer.waitForResponse(
      (response) =>
        response.ok() &&
        response.request().method() === 'GET' &&
        new URL(response.url()).pathname === notifications,
    );
    const path = `${employeeArea}/notifications`;
    await reviewer.goto(path);
    const feed = (await (await feedResponse).json()) as { items: Schema['EmployeeNotification'][] };
    const workflow = feed.items.find(
      (item) => item.workflow?.notice.key.kind === 'time.overtime-approver-reassignment',
    )?.workflow;
    expect(workflow?.isRead).toBe(false);
    const key = workflow!.notice.key;
    expect(typeof key.occurrence).toBe('string');
    expect(key.subjectId).toBe(projectId);
    const exact = BigInt(key.occurrence);
    await info.attach('occurrence-round-trip', {
      body: JSON.stringify({
        occurrence: key.occurrence,
        wouldRoundAsNumber: BigInt(Number(exact)) !== exact,
      }),
      contentType: 'application/json',
    });

    const card = reviewer
      .getByRole('listitem')
      .filter({ hasText: 'Overtime approver must be reassigned' });
    await expectScreen(reviewer, path, card);
    const marked = reviewer.waitForResponse(
      (response) =>
        response.request().method() === 'PUT' &&
        new URL(response.url()).pathname === `${notifications}/workflow/read`,
    );
    await card.getByRole('button', { name: 'Mark as read', exact: true }).click();
    const response = await marked;
    expect(response.status()).toBe(204);
    expect(response.request().postDataJSON()).toEqual(key);
    await expect(card.getByText('Read', { exact: true })).toBeVisible();
    await reviewer.reload();
    await expect(card.getByText('Read', { exact: true })).toBeVisible();
  },
);

timeReportingTest(
  'an employee corrects returned project time and the designated reviewer approves it',
  async ({ reporting }, testInfo) => {
    const {
      stamp,
      today,
      previousWorkDate,
      reviewer,
      reporter,
      employee,
      email,
      slug,
      organizationApi,
      extraAttributions,
      employeeArea,
      projectsArea,
      timeReporting,
      reviewsPath,
    } = reporting;

    expect((await reviewer.request.get(`${organizationApi}/projects/catalogue`)).status()).toBe(
      403,
    );

    await reporter.goto(reviewsPath);
    await expectScreen(
      reporter,
      reviewsPath,
      reporter.getByText(
        'Review access requires a primary or substitute reviewer designation on a project.',
      ),
    );
    await expect(reporter.getByRole('table', { name: 'Project time reports' })).toHaveCount(0);
    await reporter.goto(`${employeeArea}/inbox`);
    await openPopup(
      reporter.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
      reporter.getByRole('dialog', { name: 'Employee', exact: true }),
    );
    await reporter.getByRole('link', { name: 'Time reporting', exact: true }).click();
    await expectScreen(
      reporter,
      timeReporting,
      reporter.getByRole('heading', { name: 'My time entries', exact: true }),
    );
    await expect(reporter.getByRole('tablist', { name: 'Time reporting sections' })).toHaveCount(0);

    await reporter.getByRole('button', { name: 'New time entry', exact: true }).click();
    const editor = reporter.getByRole('dialog', { name: 'New time entry', exact: true });
    await editor.getByLabel('Hours', { exact: true }).fill('3');
    const projectField = editor.getByRole('combobox', { name: 'Project', exact: true });
    await projectField.click();
    await expect(reporter.getByRole('option', { name: 'Boreal', exact: true })).toHaveCount(0);
    await chooseOption(projectField, reporter.getByRole('option', { name: 'Atlas', exact: true }));
    const articleField = editor.getByRole('combobox', { name: 'Reporting article', exact: true });
    await articleField.click();
    await chooseOption(
      articleField,
      reporter.getByRole('option', { name: 'Development', exact: true }),
    );
    const firstWorkNote = 'Reviewed the deployment dashboard and gathered rollback readings.';
    await editor.getByLabel('Work note (optional)', { exact: true }).fill(firstWorkNote);
    await expect(editor.getByText('Morgan Reed', { exact: true })).toBeVisible();
    await reporter.screenshot({ path: testInfo.outputPath('time-entry-draft.png') });
    await editor.getByRole('button', { name: 'Save draft', exact: true }).click();
    await expectSaved(reporter);
    const myEntries = reporter.getByRole('table', { name: 'My time entries', exact: true });
    await expect(myEntries.locator('tbody').getByText('Draft', { exact: true })).toBeVisible();

    await reviewer.goto(`${projectsArea}/projects`);
    const reviewHeading = reviewer.getByRole('heading', {
      name: 'Project time reports',
      exact: true,
    });
    await expectScreen(
      reviewer,
      reviewsPath,
      reviewer.getByRole('tab', { name: 'Project overview', selected: true }),
    );
    const navTrigger = reviewer.getByRole('button', {
      name: 'Open navigation',
      exact: true,
      includeHidden: true,
    });
    const nav = reviewer.getByRole('dialog', { name: 'Projects', exact: true });
    await openPopup(navTrigger, nav);
    await expect(nav.getByRole('link', { name: 'Reviews', exact: true })).toHaveAttribute(
      'aria-current',
      'page',
    );
    await expect(nav.getByRole('link', { name: 'Customer accounts', exact: true })).toHaveCount(0);
    await closePopup(navTrigger, nav);

    const month = `${today.slice(0, 7)}-01`;
    const reviewUrl = `${reviewsPath}?month=${month}&tab=entries`;
    await reviewer.goto(`${timeReporting}?view=reviews&month=${month}`);
    await expectScreen(reviewer, reviewUrl, reviewHeading);
    await expect(reviewer.getByText(/There are no submitted or approved entries/)).toBeVisible();

    await myEntries.getByRole('checkbox', { name: /^Select Atlas/ }).check();
    await reporter.getByRole('button', { name: 'Submit selected', exact: true }).click();
    await expect(myEntries.locator('tbody').getByText('Submitted', { exact: true })).toBeVisible();
    await reporter.screenshot({ path: testInfo.outputPath('time-entry-submitted.png') });

    const notificationsUrl = `${employeeOrigin}/organizations/${slug}/notifications`;
    await reviewer.goto(notificationsUrl);
    const reviewLink = reviewer.getByRole('link', { name: 'Open reporting details', exact: true });
    await expectScreen(reviewer, notificationsUrl, reviewLink);
    await expect(reviewLink).toHaveAttribute('href', new RegExp(`month=${month}&project=`));
    await readMail(
      reviewer,
      `time-reviewer-${stamp}@example.test`,
      /^Time entries ready for review$/,
    );
    await reviewer.screenshot({ path: testInfo.outputPath('time-review-notification.png') });
    await reviewer.goto(reviewUrl);
    const records = reviewer.getByRole('table', { name: 'Project time reports', exact: true });
    await expectScreen(reviewer, reviewUrl, records);
    await expect(records.getByRole('cell', { name: 'Riley Chen', exact: true })).toBeVisible();
    await records.getByRole('button', { name: 'Atlas', exact: true }).click();
    const review = reviewer.getByRole('dialog', { name: 'Entry details', exact: true });
    await expect(review.getByRole('button', { name: 'Approve', exact: true })).toBeVisible();
    await expect(review.getByText(firstWorkNote, { exact: true })).toBeVisible();
    await reviewer.screenshot({ path: testInfo.outputPath('time-review.png') });

    const clarificationRequest = 'Please explain the release verification work.';
    await review.getByRole('button', { name: 'Return for correction', exact: true }).click();
    await review.getByLabel('Reason', { exact: true }).fill(clarificationRequest);
    await review.getByRole('button', { name: 'Return for correction', exact: true }).click();
    await expect(review).toBeHidden();

    await reporter.goto(notificationsUrl);
    const returnedNotice = reporter
      .getByRole('listitem')
      .filter({ hasText: 'Time entries returned' });
    await expectScreen(reporter, notificationsUrl, returnedNotice);
    const returnedMail = await readMail(reporter, email, /^Time entries returned$/);
    expect(returnedMail.Text).not.toContain(clarificationRequest);
    await reporter.screenshot({ path: testInfo.outputPath('returned-time-notification.png') });
    await reporter.goto(timeReporting);
    await expectScreen(reporter, timeReporting, myEntries);
    await expect(
      myEntries.locator('tbody').getByText('Returned for correction', { exact: true }),
    ).toBeVisible();
    await myEntries.getByRole('button', { name: 'Atlas', exact: true }).click();
    const edit = reporter.getByRole('dialog', { name: 'Edit time entry', exact: true });
    const clarification = 'Verified the staged deployment and rollback checklist with QA.';
    await expect(edit.getByText(clarificationRequest, { exact: true })).toBeVisible();
    await expect(edit.getByText(firstWorkNote, { exact: true })).toBeVisible();
    await expect(
      edit.getByText('Save a correction or clarification, then submit the entry again.', {
        exact: true,
      }),
    ).toBeVisible();
    await expect(edit.getByLabel('Hours', { exact: true })).toHaveValue('3');
    await edit.getByLabel('Clarification for reviewer', { exact: true }).fill(clarification);
    await edit.getByRole('button', { name: 'Save correction', exact: true }).click();
    await expectSaved(reporter);
    await myEntries.getByRole('checkbox', { name: /^Select Atlas/ }).check();
    await reporter.getByRole('button', { name: 'Submit selected', exact: true }).click();
    await expect(myEntries.locator('tbody').getByText('Submitted', { exact: true })).toBeVisible();

    await reviewer.reload();
    await expectScreen(reviewer, reviewUrl, records);
    await expect(records.getByRole('cell', { name: '3', exact: true })).toBeVisible();
    await records.getByRole('button', { name: 'Atlas', exact: true }).click();
    await expect(review.getByText(clarification, { exact: true })).toBeVisible();
    await expect(review.getByText(firstWorkNote, { exact: true })).toBeVisible();
    await expect(review.getByText(clarificationRequest, { exact: true })).toBeVisible();
    const correction = 'Please exclude the half-hour break.';
    await review.getByRole('button', { name: 'Return for correction', exact: true }).click();
    await review.getByLabel('Reason', { exact: true }).fill(correction);
    await review.getByRole('button', { name: 'Return for correction', exact: true }).click();
    await expect(review).toBeHidden();

    await reporter.reload();
    await expectScreen(reporter, timeReporting, myEntries);
    await myEntries.getByRole('button', { name: 'Atlas', exact: true }).click();
    await expect(edit.getByText(correction, { exact: true })).toBeVisible();
    await edit.getByLabel('Hours', { exact: true }).fill('2.5');
    await edit.getByRole('button', { name: 'Save correction', exact: true }).click();
    await expectSaved(reporter);
    await myEntries.getByRole('checkbox', { name: /^Select Atlas/ }).check();
    await reporter.getByRole('button', { name: 'Submit selected', exact: true }).click();
    await expect(myEntries.locator('tbody').getByText('Submitted', { exact: true })).toBeVisible();

    await reviewer.reload();
    await expectScreen(reviewer, reviewUrl, records);
    await expect(records.getByRole('cell', { name: '2.5', exact: true })).toBeVisible();
    await records.getByRole('button', { name: 'Atlas', exact: true }).click();
    await review.getByRole('button', { name: 'Approve', exact: true }).click();
    await expect(review).toBeHidden();
    await expect(records.locator('tbody').getByText('Approved', { exact: true })).toBeVisible();
    await reviewer.screenshot({ path: testInfo.outputPath('project-time-approved.png') });

    await reporter.reload();
    await expectScreen(reporter, timeReporting, myEntries);
    await expect(myEntries.locator('tbody').getByText('Approved', { exact: true })).toBeVisible();
    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      previousWorkDate,
      1.5,
      extraAttributions.get('Atlas/Testing')!,
      true,
    );
    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      today,
      0.75,
      extraAttributions.get('Mentoring/Coaching')!,
    );
    await reporter.reload();
    await expectScreen(reporter, timeReporting, myEntries);
    const mySummary = myEntries.locator('tfoot').getByRole('row', { name: 'Hours summary' });
    await expect(mySummary.getByRole('rowheader', { name: 'Hours in view' })).toBeVisible();
    await expect(mySummary.getByText('3.25 h', { exact: true })).toBeVisible();
    await expect(mySummary.getByText('Draft', { exact: true })).toBeVisible();
    await expect(mySummary.getByText('Approved', { exact: true })).toBeVisible();

    await chooseTimeFilter(reporter, 'Time span', 'Week');
    await expect(timeFilters(reporter).getByLabel('Week containing', { exact: true })).toHaveValue(
      today,
    );
    await applyTimeRange(reporter, previousWorkDate, today);
    const filters = timeFilters(reporter);
    await expectControlsAligned(
      filters.getByRole('combobox', { name: 'Time span', exact: true }),
      filters.getByRole('combobox', { name: 'Project', exact: true }),
      filters.getByRole('combobox', { name: 'Reporting article', exact: true }),
      filters.getByLabel('From date', { exact: true }),
      filters.getByLabel('To date', { exact: true }),
      filters.getByRole('button', { name: 'Apply dates', exact: true }),
    );
    await expect(mySummary.getByText('4.75 h', { exact: true })).toBeVisible();
    await chooseTimeFilter(reporter, 'Project', 'Atlas');
    await expect(mySummary.getByText('4 h', { exact: true })).toBeVisible();
    await expect(myEntries.getByRole('button', { name: 'Mentoring', exact: true })).toHaveCount(0);
    await chooseTimeFilter(reporter, 'Reporting article', 'Testing');
    await expect(mySummary.getByText('1.5 h', { exact: true })).toHaveCount(2);
    await expect(myEntries.locator('tbody').getByText('Development', { exact: true })).toHaveCount(
      0,
    );
    await reporter.screenshot({ path: testInfo.outputPath('time-reporting-filters.png') });
    await myEntries.getByRole('button', { name: 'Atlas', exact: true }).click();
    const previousEntry = reporter.getByRole('dialog', { name: 'View time entry', exact: true });
    await expect(
      previousEntry.getByRole('button', { name: 'Open reporting month', exact: true }),
    ).toBeVisible();
    await previousEntry.getByRole('button', { name: 'Close', exact: true }).click();

    await reviewer.reload();
    await expectScreen(reviewer, reviewUrl, records);
    const reviewSummary = records.locator('tfoot').getByRole('row', { name: 'Hours summary' });
    await expect(reviewSummary.getByText('2.5 h', { exact: true })).toHaveCount(2);
    await applyTimeRange(reviewer, previousWorkDate, today);
    await expect(reviewSummary.getByText('4 h', { exact: true })).toBeVisible();
    await expect(reviewSummary.getByText('Submitted', { exact: true })).toBeVisible();
    await chooseTimeFilter(reviewer, 'Reporting article', 'Testing · Atlas');
    await expect(reviewSummary.getByText('1.5 h', { exact: true })).toHaveCount(2);
    await expect(records.locator('tbody').getByText('Development', { exact: true })).toHaveCount(0);
    await reviewer.screenshot({ path: testInfo.outputPath('time-review-filters.png') });

    await reporter.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(reporter);
    const mobileSummary = reporter.getByRole('region', { name: 'Hours summary', exact: true });
    await expect(mobileSummary.getByText('1.5 h', { exact: true })).toHaveCount(2);
    await reporter.screenshot({ path: testInfo.outputPath('time-reporting-mobile.png') });

    await reporter.setViewportSize({ width: 1440, height: 1000 });
    const laterMonth = `${timeReporting}?month=${month}`;
    await reporter.goto(laterMonth);
    await expectScreen(reporter, laterMonth, myEntries);
    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      today,
      1.25,
      extraAttributions.get('Mentoring/Coaching')!,
    );
    await reporter.reload();
    await expectScreen(reporter, laterMonth, myEntries);
    await chooseTimeFilter(reporter, 'Project', 'Mentoring');
    const selectSubmittable = reporter.getByRole('checkbox', {
      name: 'Select submittable entries in view',
    });
    const coachingDraft = myEntries.getByRole('checkbox', { name: /^Select Mentoring.*0.75 h/ });
    await coachingDraft.check();
    await expect(selectSubmittable).toHaveAttribute('aria-checked', 'mixed');
    await expect(
      reporter.getByRole('status').filter({ hasText: '1 row selected · 0.75 h' }),
    ).toBeVisible();
    await selectSubmittable.click();
    await expect(selectSubmittable).toBeChecked();
    await expect(
      reporter.getByRole('status').filter({ hasText: '2 rows selected · 2 h' }),
    ).toBeVisible();
    await reporter.screenshot({
      path: testInfo.outputPath('employee-bulk-submit.png'),
      animations: 'disabled',
    });
    await reporter.getByRole('button', { name: 'Submit selected', exact: true }).click();
    await expect(myEntries.locator('tbody').getByText('Submitted', { exact: true })).toHaveCount(2);
  },
);

timeReportingTest(
  'reporting deadlines and coverage show what needs approval and respect coordinator access',
  async ({ reporting }, testInfo) => {
    const {
      stamp,
      previousWorkDate,
      reviewer,
      reporter,
      employee,
      owner,
      slug,
      organizationName,
      organizationApi,
      headers,
      grantVersions,
      accountName,
      extraAttributions,
      timeReporting,
      reviewsPath,
    } = reporting;

    const myEntries = reporter.getByRole('table', { name: 'My time entries', exact: true });
    const records = reviewer.getByRole('table', { name: 'Project time reports', exact: true });
    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      previousWorkDate,
      1.5,
      extraAttributions.get('Atlas/Testing')!,
      true,
    );
    await reviewer.setViewportSize({ width: 1440, height: 1000 });
    await reviewer.goto(`${organizationOrigin}/organizations/${slug}`);
    await reviewer.getByRole('tab', { name: 'Time reporting', exact: true }).click();
    const weeklyDeadline = reviewer.getByRole('combobox', { name: 'Weekly deadline day' });
    await weeklyDeadline.click();
    await chooseOption(
      weeklyDeadline,
      reviewer.getByRole('option', { name: 'Friday', exact: true }),
    );
    const weeklyTime = reviewer.getByLabel('Weekly cutoff time', { exact: true });
    await weeklyTime.fill('12:00');
    await expectControlsAligned(weeklyDeadline, weeklyTime);
    await reviewer.getByRole('checkbox', { name: 'Use a month-end deadline' }).check();
    await reviewer.getByLabel('Days before month end', { exact: true }).fill('3');
    await reviewer.getByLabel('Month-end cutoff time', { exact: true }).fill('16:30');
    await reviewer.getByLabel('Default weekly hours', { exact: true }).fill('1');
    await reviewer.getByRole('button', { name: 'Save reporting settings' }).click();
    await expectSaved(reviewer);
    await reviewer.screenshot({
      path: testInfo.outputPath('reporting-deadline-settings.png'),
      fullPage: true,
    });

    await reviewer.getByRole('tab', { name: 'Reporting coverage', exact: true }).click();
    await reviewer.getByRole('tab', { name: 'People', exact: true }).click();
    const periodDate = reviewer.getByLabel('Date in period', { exact: true });
    const coordinatorCoverage = reviewer.getByRole('table', { name: 'Reporting coverage' });
    const employeeRow = coordinatorCoverage.getByRole('row', { name: /Riley Chen/ });
    await expect(coordinatorCoverage).toBeVisible();
    await expectControlsAligned(
      reviewer.getByRole('combobox', { name: 'Time span', exact: true }),
      periodDate,
    );
    await periodDate.fill(previousWorkDate);
    await expect(employeeRow.getByText('Overdue', { exact: true })).toBeVisible();
    await periodDate.blur();
    await reviewer.screenshot({ path: testInfo.outputPath('reporting-deadline-overdue.png') });

    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      previousWorkDate,
      8,
      extraAttributions.get('Atlas/Testing')!,
    );
    await reporter.setViewportSize({ width: 1440, height: 1000 });
    const lateMonth = `${timeReporting}?month=${previousWorkDate.slice(0, 7)}-01`;
    await reporter.goto(lateMonth);
    const ownCoverage = reporter.getByRole('region', { name: 'Reporting coverage', exact: true });
    await expectScreen(reporter, lateMonth, ownCoverage);
    await expect(ownCoverage.getByText('Overdue', { exact: true })).toBeVisible();
    await myEntries.getByRole('checkbox', { name: /^Select Atlas.*8 h/ }).check();
    await reporter.getByRole('button', { name: 'Submit selected', exact: true }).click();
    await expect(ownCoverage.getByText('Completed late', { exact: true })).toBeVisible();
    await expect(
      reporter.getByRole('button', { name: 'New time entry', exact: true }),
    ).toBeEnabled();
    await reporter.screenshot({
      path: testInfo.outputPath('reporting-deadline-completed-late.png'),
    });

    await reviewer.reload();
    await reviewer.getByRole('tab', { name: 'Reporting coverage', exact: true }).click();
    await reviewer.getByRole('tab', { name: 'People', exact: true }).click();
    await expect(coordinatorCoverage).toBeVisible();
    await periodDate.fill(previousWorkDate);
    await expect(employeeRow.getByText('Completed late', { exact: true })).toBeVisible();

    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      previousWorkDate,
      2,
      extraAttributions.get('Mentoring/Coaching')!,
      true,
    );
    const priorMonth = previousWorkDate.slice(0, 7) + '-01';
    const priorReviews = `${reviewsPath}?month=${priorMonth}&tab=entries`;
    await reviewer.goto(priorReviews);
    await expectScreen(reviewer, priorReviews, records);
    await chooseTimeFilter(reviewer, 'Status', 'Awaiting approval');
    await records.getByRole('checkbox', { name: /^Select Riley Chen: Atlas.*8 h/ }).check();
    await records.getByRole('checkbox', { name: /^Select Riley Chen: Mentoring.*2 h/ }).check();
    const approveSelected = reviewer.getByRole('button', {
      name: 'Approve selected (2)',
      exact: true,
    });
    await expect(approveSelected).toBeEnabled();
    await expect(
      reviewer.getByRole('status').filter({ hasText: '2 rows selected · 10 h' }),
    ).toBeVisible();
    const peopleCoverageLink = reviewer.getByRole('link', { name: 'Open People coverage' });
    await expect(peopleCoverageLink).toHaveAttribute(
      'href',
      `${organizationOrigin}/organizations/${slug}?coverage=people&period=Month&date=${priorMonth}`,
    );
    await expect(
      reviewer.getByRole('checkbox', { name: 'Select submitted entries in view', exact: true }),
    ).toHaveAttribute('aria-checked', 'mixed');
    await reviewer.screenshot({
      path: testInfo.outputPath('project-bulk-approval.png'),
      animations: 'disabled',
    });
    await approveSelected.click();
    await expect(
      reviewer.getByRole('status').filter({ hasText: '2 time entries approved.' }),
    ).toBeVisible();
    await expect(records.getByRole('row', { name: /Riley Chen.*Mentoring/ })).toHaveCount(0);
    await timeFilters(reviewer).getByRole('button', { name: 'Clear filters', exact: true }).click();
    await expect(records.locator('tbody').getByText('Approved', { exact: true })).toHaveCount(2);

    await reviewer.getByRole('tab', { name: 'Project coverage', exact: true }).click();
    const projectCoverage = reviewer.getByRole('table', { name: 'Project coverage', exact: true });
    const atlasCoverage = projectCoverage.getByRole('row', { name: /Riley Chen/ });
    const noSubmittedHours = projectCoverage.getByRole('row', { name: /Morgan Reed/ });
    await expect(atlasCoverage.getByRole('cell', { name: '8 h', exact: true })).toBeVisible();
    await expect(atlasCoverage.getByRole('cell', { name: '1.5 h', exact: true })).toBeVisible();
    await expect(noSubmittedHours.getByText('No submitted hours', { exact: true })).toBeVisible();
    const coverageProject = reviewer.getByRole('combobox', { name: 'Project', exact: true });
    await expect(coverageProject).toBeEnabled();
    await reviewer.screenshot({
      path: testInfo.outputPath('project-reporting-coverage.png'),
      animations: 'disabled',
    });
    await coverageProject.click();
    await chooseOption(
      coverageProject,
      reviewer.getByRole('option', { name: 'Mentoring', exact: true }),
    );
    await expect(
      projectCoverage
        .getByRole('row', { name: /Riley Chen/ })
        .getByText('Reviewed', { exact: true }),
    ).toBeVisible();
    await expect(noSubmittedHours).toHaveCount(0);

    const reviewerOverviewUrl = `${reviewsPath}?month=${priorMonth}`;
    await reviewer.goto(reviewerOverviewUrl);
    const accountGroup = reviewer.getByRole('region', { name: accountName, exact: true });
    await expectScreen(reviewer, reviewerOverviewUrl, accountGroup);
    const atlasOverview = accountGroup.getByRole('row', { name: /Atlas/ });
    await expect(atlasOverview.getByRole('cell', { name: '8 h', exact: true })).toBeVisible();
    await expect(atlasOverview.getByText('1 awaiting approval', { exact: true })).toBeVisible();
    await expect(accountGroup.getByText('0 of 1 reviewed')).toBeVisible();
    await expect(accountGroup.getByText('Boreal', { exact: true })).toHaveCount(0);
    const internalGroup = reviewer.getByRole('region', { name: 'Internal projects', exact: true });
    await expect(
      internalGroup
        .getByRole('row', { name: /Mentoring/ })
        .getByText('All submitted time reviewed', { exact: true }),
    ).toBeVisible();
    await reviewer.screenshot({
      path: testInfo.outputPath('project-reporting-overview-reviewer.png'),
      animations: 'disabled',
    });
    await reviewer.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(reviewer);
    await reviewer.screenshot({
      path: testInfo.outputPath('project-reporting-overview-mobile.png'),
      animations: 'disabled',
    });
    await reviewer.setViewportSize({ width: 1440, height: 1000 });
    const overviewSpan = reviewer.getByRole('combobox', { name: 'Time span', exact: true });
    await overviewSpan.click();
    await chooseOption(overviewSpan, reviewer.getByRole('option', { name: 'Week', exact: true }));
    await reviewer.getByLabel('Date in period', { exact: true }).fill(previousWorkDate);
    await expect(atlasOverview.getByText('1 awaiting approval', { exact: true })).toBeVisible();
    await accountGroup.getByRole('button', { name: 'Atlas', exact: true }).click();
    await expect(records).toBeVisible();
    await expect(timeFilters(reviewer).getByLabel('Week containing')).toHaveValue(previousWorkDate);
    await expect(
      timeFilters(reviewer).getByRole('combobox', { name: 'Project', exact: true }),
    ).toHaveValue('Atlas');
    await expect(records.getByRole('button', { name: 'Mentoring', exact: true })).toHaveCount(0);
    await expect(
      records.getByRole('row', { name: /Riley Chen.*Atlas.*Testing.*8.*Approved/ }),
    ).toBeVisible();
    await reviewer.screenshot({
      path: testInfo.outputPath('project-reporting-overview-drilldown.png'),
      animations: 'disabled',
    });

    const peopleCoverageUrl = `${organizationOrigin}/organizations/${slug}?coverage=people&period=Week&date=${previousWorkDate}`;
    await peopleCoverageLink.click();
    await expectScreen(reviewer, peopleCoverageUrl, coordinatorCoverage);
    await expect(
      reviewer.getByRole('tab', { name: 'People', exact: true, selected: true }),
    ).toBeVisible();
    await expect(reviewer.getByRole('combobox', { name: 'Time span', exact: true })).toHaveValue(
      'Week',
    );
    await expect(periodDate).toHaveValue(previousWorkDate);
    await reviewer.screenshot({
      path: testInfo.outputPath('people-coverage-from-project-reviews.png'),
      animations: 'disabled',
    });

    const oversightPath = `${organizationApi}/time-reporting/coverage/review-oversight`;
    expect((await reporter.request.get(oversightPath)).status()).toBe(403);
    const organizationUrl = `${organizationOrigin}/organizations/${slug}`;
    await reviewer.goto(organizationUrl);
    await expectScreen(
      reviewer,
      organizationUrl,
      reviewer.getByRole('heading', { name: organizationName, exact: true }),
    );
    await reviewer.getByRole('tab', { name: 'Reporting coverage', exact: true }).click();
    await reviewer.getByLabel('Date in period', { exact: true }).fill(previousWorkDate);
    const borealOverview = accountGroup.getByRole('row', { name: /Boreal/ });
    await expect(borealOverview.getByText('No submissions', { exact: true })).toBeVisible();
    await expect(borealOverview.getByText('No available reviewer', { exact: true })).toBeVisible();
    await expect(atlasOverview.getByText('1 awaiting approval', { exact: true })).toBeVisible();
    await expect(accountGroup.getByText('0 of 2 reviewed')).toBeVisible();
    await expect
      .poll(async () => {
        const offsets = await Promise.all(
          ['Available reviewers', 'Approved', 'Awaiting resubmission', 'Status'].map(
            async (name) => {
              const [customer, internal] = await Promise.all(
                [accountGroup, internalGroup].map((group) =>
                  group.getByRole('columnheader', { name, exact: true }).boundingBox(),
                ),
              );
              return customer && internal
                ? Math.abs(customer.x - internal.x)
                : Number.POSITIVE_INFINITY;
            },
          ),
        );
        return Math.max(...offsets);
      })
      .toBeLessThanOrEqual(1);
    await reviewer.getByLabel('Date in period', { exact: true }).blur();
    await reviewer.screenshot({
      path: testInfo.outputPath('project-reporting-overview-organization.png'),
      animations: 'disabled',
    });
    const overviewReviewer = reviewer.getByRole('combobox', { name: 'Reviewer', exact: true });
    await overviewReviewer.click();
    await chooseOption(
      overviewReviewer,
      reviewer.getByRole('option', { name: 'Morgan Reed', exact: true }),
    );
    await expect(accountGroup.getByText('0 of 1 reviewed')).toBeVisible();
    await expect(borealOverview).toHaveCount(0);
    await reviewer.getByRole('tab', { name: 'Approval oversight', exact: true }).click();
    const issues = reviewer.getByRole('table', { name: 'Projects needing attention', exact: true });
    const pendingAtlas = issues.getByRole('row', { name: /Atlas/ });
    const unassignedBoreal = issues.getByRole('row', { name: /Boreal/ });
    await expect(pendingAtlas.getByText('Morgan Reed', { exact: true })).toBeVisible();
    await expect(pendingAtlas.getByRole('cell', { name: '1', exact: true })).toBeVisible();
    await expect(pendingAtlas.locator('time')).toHaveAttribute('datetime', /T/);
    await expect(
      unassignedBoreal.getByText('No available reviewer', { exact: true }),
    ).toBeVisible();
    await expect(issues.getByRole('row', { name: /Mentoring/ })).toHaveCount(0);
    await reviewer.screenshot({
      path: testInfo.outputPath('approval-oversight.png'),
      animations: 'disabled',
    });

    const issue = reviewer.getByRole('combobox', { name: 'Show', exact: true });
    await issue.click();
    await chooseOption(
      issue,
      reviewer.getByRole('option', { name: 'No available reviewer', exact: true }),
    );
    await expect(unassignedBoreal).toBeVisible();
    await expect(pendingAtlas).toHaveCount(0);
    await issue.click();
    await chooseOption(
      issue,
      reviewer.getByRole('option', { name: 'Awaiting approval', exact: true }),
    );
    await expect(pendingAtlas).toBeVisible();
    await expect(unassignedBoreal).toHaveCount(0);
    const refresh = reviewer.getByRole('button', { name: 'Refresh', exact: true });
    await refresh.click();
    await expect(refresh).toBeEnabled();
    await expect(pendingAtlas).toBeVisible();
    await reviewer.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(reviewer);

    await reviewer.goto(organizationUrl);
    await reviewer.getByRole('tab', { name: 'Time reporting', exact: true }).click();
    async function chooseDeadlineOption(label: string, option: string) {
      const control = reviewer.getByRole('combobox', { name: label, exact: true });
      await control.click();
      await chooseOption(control, reviewer.getByRole('option', { name: option, exact: true }));
    }
    await chooseDeadlineOption('Cutoff relative to month end', 'After month end');
    await reviewer.getByLabel('Days after month end', { exact: true }).fill('2');
    await chooseDeadlineOption('Count days as', 'Working days');
    let previewYear = new Date(stamp).getUTCFullYear() + 1;
    while (new Date(Date.UTC(previewYear, 0, 31)).getUTCDay() !== 5) previewYear++;
    const previewAnchor = `${previewYear}-01-31`;
    const overrideDate = `${previewYear}-02-06`;
    const previewDate = reviewer.getByLabel('Date in preview period', { exact: true });
    await previewDate.fill(previewAnchor);
    const preview = reviewer.getByRole('button', { name: 'Preview deadline', exact: true });
    await preview.click();
    const deadlineResult = reviewer.getByRole('status').filter({ has: reviewer.locator('time') });
    await expect(deadlineResult.locator('time')).toHaveAttribute(
      'datetime',
      new RegExp(`^${previewYear}-02-04T16:30:00`),
    );

    await chooseDeadlineOption('Weekly deadline day', 'Monday');
    await chooseDeadlineOption('Cutoff week', 'Following week');
    await chooseDeadlineOption('Weekly non-working day', 'Next working day');
    await chooseDeadlineOption('Preview period', 'Week');
    await preview.click();
    await expect(deadlineResult.locator('time')).toHaveAttribute(
      'datetime',
      new RegExp(`^${previewYear}-02-03T12:00:00`),
    );
    await chooseDeadlineOption('Weekly deadline day', 'Disabled');
    await preview.click();
    await expect(
      reviewer.getByRole('status').filter({ hasText: 'No deadline for this period.' }),
    ).toBeVisible();

    await reviewer.getByRole('button', { name: 'Add one-off deadline', exact: true }).click();
    const overrides = reviewer.getByRole('group', { name: 'One-off deadlines' });
    await overrides.getByLabel('Date in period', { exact: true }).fill(previewAnchor);
    await reviewer.getByLabel('Override date', { exact: true }).fill(overrideDate);
    await reviewer.getByLabel('Override time', { exact: true }).fill('15:30');
    await chooseDeadlineOption('Preview period', 'Reporting month');
    await preview.click();
    await expect(deadlineResult.locator('time')).toHaveAttribute(
      'datetime',
      new RegExp(`^${overrideDate}T15:30:00`),
    );
    await reviewer.getByRole('button', { name: 'Save reporting settings', exact: true }).click();
    await expectSaved(reviewer);
    await reviewer.reload();
    await reviewer.getByRole('tab', { name: 'Time reporting', exact: true }).click();
    await expect(weeklyDeadline).toHaveValue('Disabled');
    await expect(reviewer.getByLabel('Override date', { exact: true })).toHaveValue(overrideDate);
    await previewDate.fill(previewAnchor);
    await preview.click();
    await expect(deadlineResult.locator('time')).toHaveAttribute(
      'datetime',
      new RegExp(`^${overrideDate}T15:30:00`),
    );
    await reviewer.getByText('Reporting deadlines', { exact: true }).scrollIntoViewIfNeeded();
    await reviewer.screenshot({
      path: testInfo.outputPath('flexible-deadline-settings.png'),
      animations: 'disabled',
      fullPage: true,
    });

    const coveragePermission = 'time-reporting.coverage.view';
    await expect(
      await reviewer.request.put(`${organizationApi}/business-grants/${owner.user.id}`, {
        headers,
        data: {
          permission: coveragePermission,
          isGranted: false,
          expectedVersion: grantVersions.get(coveragePermission)!,
        },
      }),
    ).toBeOK();
    await reviewer.setViewportSize({ width: 1440, height: 1000 });
    await reviewer.goto(priorReviews);
    await expectScreen(reviewer, priorReviews, records);
    await expect(peopleCoverageLink).toHaveCount(0);
    await reviewer.goto(peopleCoverageUrl);
    await expectScreen(
      reviewer,
      peopleCoverageUrl,
      reviewer.getByRole('heading', { name: organizationName, exact: true }),
    );
    await expect(
      reviewer.getByRole('tab', { name: 'Reporting coverage', exact: true }),
    ).toHaveCount(0);
    expect(
      (
        await reviewer.request.get(`${organizationApi}/time-reporting/coverage/people`, {
          params: { period: 'Week', date: previousWorkDate },
        })
      ).status(),
    ).toBe(403);
  },
);

timeReportingTest(
  'a coordinator cannot count their own pending leave at month closure',
  async ({
    reporting: {
      reviewer,
      employee,
      slug,
      organizationApi,
      headers,
      previousWorkDate,
      extraAttributions,
    },
  }) => {
    const month = `${previousWorkDate.slice(0, 7)}-01`;
    const people = await reviewer.request.get(`${organizationApi}/personnel/people`);
    await expect(people).toBeOK();
    const peopleList = (await people.json()) as Schema['PersonSummary'][];
    const subject = peopleList.find((person) => person.displayName === 'Morgan Reed')!;
    const approverGrant = await reviewer.request.put(
      `${organizationApi}/business-grants/${employee.user.id}`,
      {
        headers,
        data: { permission: 'personnel.absence.approve', isGranted: true, expectedVersion: 0 },
      },
    );
    await expect(approverGrant).toBeOK();
    const settingsUrl = `${organizationApi}/time-reporting/settings`;
    const settingsResponse = await reviewer.request.get(settingsUrl);
    await expect(settingsResponse).toBeOK();
    const { settings } =
      (await settingsResponse.json()) as Schema['TimeReportingSettingsWorkspace'];
    await expect(
      await reviewer.request.put(settingsUrl, {
        headers,
        data: {
          defaultWeeklyHours: 1,
          personalTargets: [],
          mappings: [{ category: 1, ...extraAttributions.get('Mentoring/Coaching')! }],
          deadlines: settings.deadlines,
          expectedVersion: settings.version,
        } satisfies Schema['SaveTimeReportingSettings'],
      }),
    ).toBeOK();
    await expect(
      await reviewer.request.post(
        `${organizationApi}/personnel/people/${subject.slug}/absences/leave`,
        {
          headers,
          data: {
            period: { startOn: month, endOn: previousWorkDate, hours: null },
            isPaid: true,
            approverUserIds: [employee.user.id],
            coveringUserId: employee.user.id,
          } satisfies Schema['RequestLeave'],
        },
      ),
    ).toBeOK();

    const coverageUrl = `${organizationOrigin}/organizations/${slug}?coverage=people&period=Month&date=${month}`;
    await reviewer.goto(coverageUrl);
    const own = reviewer
      .getByRole('table', { name: 'Reporting coverage', exact: true })
      .getByRole('row', { name: /Morgan Reed/ });
    await own.getByRole('button', { name: 'Review closure', exact: true }).click();
    const dialog = reviewer.getByRole('alertdialog', { name: 'Close month for Morgan Reed' });
    await expect(dialog.getByRole('checkbox', { name: /pending leave provisionally/ })).toHaveCount(
      0,
    );
    await expect(dialog.getByRole('button', { name: 'Close month', exact: true })).toBeDisabled();
  },
);

historicalOvertimeTest(
  'a coordinator closes a reporting month and reviewers resolve later adjustments and reallocations',
  async ({ reporting }, testInfo) => {
    const {
      today,
      previousWorkDate,
      reviewer,
      reporter,
      employee,
      slug,
      organizationApi,
      headers,
      extraAttributions,
      timeReporting,
      reviewsPath,
    } = reporting;

    const myEntries = reporter.getByRole('table', { name: 'My time entries', exact: true });
    const records = reviewer.getByRole('table', { name: 'Project time reports', exact: true });
    const priorMonth = previousWorkDate.slice(0, 7) + '-01';
    const priorReviews = `${reviewsPath}?month=${priorMonth}&tab=entries`;
    const organizationUrl = `${organizationOrigin}/organizations/${slug}`;
    const periodDate = reviewer.getByLabel('Date in period', { exact: true });
    const coordinatorCoverage = reviewer.getByRole('table', { name: 'Reporting coverage' });
    const employeeRow = coordinatorCoverage.getByRole('row', { name: /Riley Chen/ });
    const lateMonth = `${timeReporting}?month=${previousWorkDate.slice(0, 7)}-01`;
    await setLowWeeklyTarget(reviewer, organizationApi, headers);
    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      previousWorkDate,
      8,
      extraAttributions.get('Atlas/Testing')!,
      true,
      { reviewer, headers },
    );
    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      previousWorkDate,
      1.5,
      extraAttributions.get('Atlas/Testing')!,
      true,
    );

    await reporter.goto(lateMonth);
    const overtimeTab = reporter.getByRole('tab', { name: 'Overtime', exact: true });
    await overtimeTab.click();
    await reporter.getByLabel('Week containing', { exact: true }).fill(previousWorkDate);
    await reporter.getByRole('button', { name: 'Request overtime', exact: true }).click();
    const requestEditor = reporter.getByRole('dialog', { name: 'Request overtime', exact: true });
    const workEntry = requestEditor.getByRole('combobox', {
      name: 'Reported work entry',
      exact: true,
    });
    await workEntry.click();
    await chooseOption(workEntry, reporter.getByRole('option', { name: /Atlas.*up to 8 h/ }));
    await requestEditor.getByLabel('Overtime hours', { exact: true }).fill('2');
    await requestEditor
      .getByLabel('Description (optional)', { exact: true })
      .fill('Production incident.');
    await requestEditor.getByRole('button', { name: 'Send overtime request', exact: true }).click();
    await expect(requestEditor).toBeHidden();
    const ownOvertime = reporter.getByRole('table', { name: 'Overtime requests', exact: true });
    await expect(ownOvertime.getByText('Awaiting authorization', { exact: true })).toBeVisible();
    await reporter.screenshot({
      path: testInfo.outputPath('employee-overtime-pending.png'),
      animations: 'disabled',
    });

    await reviewer.setViewportSize({ width: 1440, height: 1000 });
    await reviewer.goto(priorReviews);
    await reviewer.getByRole('tab', { name: 'Overtime approvals', exact: true }).click();
    const approvalQueue = reviewer.getByRole('table', { name: 'Overtime requests', exact: true });
    await approvalQueue.getByRole('button', { name: 'Atlas', exact: true }).click();
    const overtimeDecision = reviewer.getByRole('dialog', {
      name: 'Overtime request details',
      exact: true,
    });
    await expect(overtimeDecision.getByText('Production incident.', { exact: true })).toBeVisible();
    await expect(
      overtimeDecision.getByRole('button', { name: 'Authorize overtime', exact: true }),
    ).toBeVisible();
    await reviewer.screenshot({
      path: testInfo.outputPath('project-overtime-decision.png'),
      animations: 'disabled',
    });
    await overtimeDecision.getByRole('button', { name: 'Refuse overtime', exact: true }).click();
    const refusal = 'Outside the agreed support window.';
    await overtimeDecision.getByLabel('Decision note', { exact: true }).fill(refusal);
    await overtimeDecision.getByRole('button', { name: 'Refuse overtime', exact: true }).click();
    await expect(overtimeDecision).toBeHidden();
    await expect(approvalQueue.getByText('Overtime refused', { exact: true })).toBeVisible();

    await reporter.reload();
    await expectScreen(reporter, `${lateMonth}&section=overtime`, overtimeTab);
    await expect(overtimeTab).toHaveAttribute('aria-selected', 'true');
    await reporter.getByLabel('Week containing', { exact: true }).fill(previousWorkDate);
    await expect(ownOvertime.getByText('Overtime refused', { exact: true })).toBeVisible();
    await expect(ownOvertime.getByText(refusal, { exact: true })).toBeVisible();
    await reporter.screenshot({
      path: testInfo.outputPath('employee-overtime-refused.png'),
      animations: 'disabled',
    });
    await reporter.getByRole('tab', { name: 'My time', exact: true }).click();
    await expectScreen(reporter, lateMonth, myEntries);
    await expect(myEntries.getByRole('row', { name: /Atlas.*Testing.*8.*Approved/ })).toBeVisible();

    await reviewer.goto(organizationUrl);
    await reviewer.getByRole('tab', { name: 'Reporting coverage', exact: true }).click();
    await reviewer.getByRole('tab', { name: 'People', exact: true }).click();
    await expect(coordinatorCoverage).toBeVisible();
    await periodDate.fill(previousWorkDate);
    const coordinatorRow = coordinatorCoverage.getByRole('row', { name: /Morgan Reed/ });
    await expect(employeeRow.getByText('Needs attention', { exact: true })).toBeVisible();
    await employeeRow.getByRole('button', { name: 'Review closure', exact: true }).click();
    const closeMonth = reviewer.getByRole('alertdialog', { name: 'Close month for Riley Chen' });
    await expect(
      closeMonth.getByText('Finish reviewing all work entries and resolve any drafts or returns.'),
    ).toBeVisible();
    await expect(
      closeMonth.getByRole('button', { name: 'Close month', exact: true }),
    ).toBeDisabled();
    await reviewer.screenshot({
      path: testInfo.outputPath('reporting-month-blocked.png'),
      animations: 'disabled',
    });
    await closeMonth.getByRole('button', { name: 'Cancel', exact: true }).click();

    await reviewer.goto(priorReviews);
    await expectScreen(reviewer, priorReviews, records);
    const finalReview = records.getByRole('checkbox', {
      name: /^Select Riley Chen: Atlas.*1\.5 h/,
    });
    await finalReview.check();
    await reviewer.getByRole('button', { name: 'Approve selected (1)', exact: true }).click();
    await expect(finalReview).toHaveCount(0);

    await reviewer.goto(organizationUrl);
    await reviewer.getByRole('tab', { name: 'Reporting coverage', exact: true }).click();
    await reviewer.getByRole('tab', { name: 'People', exact: true }).click();
    await expect(coordinatorCoverage).toBeVisible();
    await periodDate.fill(previousWorkDate);
    await expect(employeeRow.getByText('Ready to close', { exact: true })).toBeVisible();
    await expect(coordinatorRow.getByText('Needs attention', { exact: true })).toBeVisible();
    await employeeRow.getByRole('button', { name: 'Review closure', exact: true }).click();
    await expect(closeMonth).toBeVisible();
    await reviewer.screenshot({
      path: testInfo.outputPath('reporting-month-ready.png'),
      animations: 'disabled',
    });
    await closeMonth.getByRole('button', { name: 'Close month', exact: true }).click();
    await expect(closeMonth).toBeHidden();
    await expect(employeeRow.getByText('Closed', { exact: true })).toBeVisible();
    await expect(coordinatorRow.getByText('Needs attention', { exact: true })).toBeVisible();
    await reviewer.screenshot({
      path: testInfo.outputPath('reporting-month-closed.png'),
      animations: 'disabled',
    });

    await reporter.goto(lateMonth);
    await expectScreen(reporter, lateMonth, myEntries);
    await expect(reporter.getByText(/^Month closed on /)).toBeVisible();
    await expect(reporter.getByRole('button', { name: 'New time entry', exact: true })).toHaveCount(
      0,
    );
    await expect(myEntries.getByRole('row', { name: /Atlas.*Testing.*8.*Approved/ })).toBeVisible();
    await reporter.screenshot({
      path: testInfo.outputPath('reporting-month-employee.png'),
      animations: 'disabled',
    });

    await reviewer.goto(priorReviews);
    await expectScreen(reviewer, priorReviews, records);
    await records
      .getByRole('row', { name: /Riley Chen.*Atlas.*Testing.*8.*Approved/ })
      .getByRole('button', { name: 'Atlas', exact: true })
      .click();
    const closedEntry = reviewer.getByRole('dialog', { name: 'Entry details', exact: true });
    await expect(closedEntry.getByText('Closed', { exact: true })).toBeVisible();
    await expect(closedEntry.getByRole('button', { name: /^Return/ })).toHaveCount(0);

    await myEntries
      .getByRole('row', { name: /Atlas.*Testing.*8.*Approved/ })
      .getByRole('button', { name: 'Atlas', exact: true })
      .click();
    await reporter.getByRole('button', { name: 'Add hours adjustment', exact: true }).click();
    const adjustmentEditor = reporter.getByRole('dialog', {
      name: 'Add hours adjustment',
      exact: true,
    });
    const targetMonth = today.slice(0, 7) + '-01';
    await expect(adjustmentEditor.getByLabel('Reporting month', { exact: true })).toHaveValue(
      today.slice(0, 7),
    );
    await expectControlsAligned(
      adjustmentEditor.getByLabel('Reporting month', { exact: true }),
      adjustmentEditor.getByLabel('Hours to add or subtract', { exact: true }),
    );
    await adjustmentEditor.getByLabel('Hours to add or subtract', { exact: true }).fill('2');
    const correctionReason = 'Two hours of incident follow-up were omitted.';
    await adjustmentEditor.getByLabel('Correction reason', { exact: true }).fill(correctionReason);
    await reporter.screenshot({
      path: testInfo.outputPath('hours-adjustment-create.png'),
      animations: 'disabled',
    });
    await adjustmentEditor.getByRole('button', { name: 'Save draft', exact: true }).click();

    const laterMonth = `${timeReporting}?month=${targetMonth}`;
    const adjustmentRow = myEntries.getByRole('row', {
      name: /Hours adjustment.*Atlas.*Testing.*\+2/,
    });
    await expectScreen(reporter, laterMonth, adjustmentRow);
    await expect(adjustmentRow.getByText('Draft', { exact: true })).toBeVisible();
    await adjustmentRow.getByRole('checkbox').check();
    await reporter.getByRole('button', { name: 'Submit selected', exact: true }).click();
    await expect(adjustmentRow.getByText('Submitted', { exact: true })).toBeVisible();
    await expect(myEntries.getByText('Current-period hours', { exact: true })).toBeVisible();
    await reporter.screenshot({
      path: testInfo.outputPath('hours-adjustment-submitted.png'),
      animations: 'disabled',
    });
    await reporter.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(reporter);
    await reporter.screenshot({
      path: testInfo.outputPath('hours-adjustment-mobile.png'),
      animations: 'disabled',
    });
    await reporter.setViewportSize({ width: 1440, height: 1000 });

    const laterReviews = `${reviewsPath}?month=${targetMonth}&tab=entries`;
    await reviewer.goto(laterReviews);
    await expectScreen(reviewer, laterReviews, records);
    const queuedAdjustment = records.getByRole('row', {
      name: /Riley Chen.*Hours adjustment.*Atlas.*Testing.*\+2/,
    });
    await queuedAdjustment.getByRole('button', { name: 'Atlas', exact: true }).click();
    const reviewAdjustment = reviewer.getByRole('dialog', { name: 'Entry details', exact: true });
    await expect(
      reviewAdjustment.locator('dd').filter({ hasText: correctionReason }),
    ).toBeVisible();
    await reviewer.screenshot({
      path: testInfo.outputPath('hours-adjustment-project-review.png'),
      animations: 'disabled',
    });
    await reviewAdjustment.getByRole('button', { name: 'Approve', exact: true }).click();
    await expect(queuedAdjustment.getByText('Approved', { exact: true })).toBeVisible();

    await reviewer.getByRole('tab', { name: 'Overtime approvals', exact: true }).click();
    await approvalQueue.getByRole('button', { name: 'Atlas', exact: true }).click();
    await expect(overtimeDecision.getByText(correctionReason, { exact: true })).toBeVisible();
    await expect(
      overtimeDecision.getByText('Original workweek starting', { exact: true }),
    ).toBeVisible();
    await reviewer.screenshot({
      path: testInfo.outputPath('hours-adjustment-overtime.png'),
      animations: 'disabled',
    });
    await overtimeDecision.getByRole('button', { name: 'Authorize overtime', exact: true }).click();
    await expect(overtimeDecision).toBeHidden();

    await reporter.goto(lateMonth);
    await expectScreen(reporter, lateMonth, myEntries);
    await expect(myEntries.getByRole('row', { name: /Atlas.*Testing.*8.*Approved/ })).toBeVisible();
    await expect(myEntries.getByText('Hours adjustment', { exact: true })).toHaveCount(0);

    const draftTransfer = async (
      project: string,
      article: string,
      hours: string,
      reason: string,
      screenshot: string,
    ) => {
      await reporter.goto(lateMonth);
      await expectScreen(reporter, lateMonth, myEntries);
      await myEntries
        .getByRole('row', { name: /Atlas.*Testing.*8.*Approved/ })
        .getByRole('button', { name: 'Atlas', exact: true })
        .click();
      await reporter.getByRole('button', { name: 'Reallocate hours', exact: true }).click();
      const transferEditor = reporter.getByRole('dialog', {
        name: 'Reallocate hours',
        exact: true,
      });
      const projectOption = transferEditor.getByRole('combobox', {
        name: 'Destination project',
        exact: true,
      });
      await projectOption.click();
      await chooseOption(
        projectOption,
        reporter.getByRole('option', { name: project, exact: true }),
      );
      const articleOption = transferEditor.getByRole('combobox', {
        name: 'Destination reporting article',
        exact: true,
      });
      await articleOption.click();
      await chooseOption(
        articleOption,
        reporter.getByRole('option', { name: article, exact: true }),
      );
      await transferEditor.getByLabel('Hours to move', { exact: true }).fill(hours);
      await transferEditor.getByLabel('Correction reason', { exact: true }).fill(reason);
      await expectControlsAligned(
        transferEditor.getByLabel('Reporting month', { exact: true }),
        transferEditor.getByLabel('Hours to move', { exact: true }),
      );
      await reporter.screenshot({ path: testInfo.outputPath(screenshot), animations: 'disabled' });
      await transferEditor.getByRole('button', { name: 'Save draft', exact: true }).click();
      await expectScreen(reporter, laterMonth, myEntries);
    };

    await draftTransfer(
      'Mentoring',
      'Coaching',
      '2',
      'Coaching hours were logged under Atlas testing.',
      'reallocation-editor.png',
    );
    const outgoing = myEntries.getByRole('row', { name: /Reallocation out.*Atlas.*Testing/ });
    const incoming = myEntries.getByRole('row', { name: /Reallocation in.*Mentoring.*Coaching/ });
    await expect(incoming.getByText('Draft', { exact: true })).toBeVisible();
    await expect(incoming.getByRole('checkbox')).toHaveCount(0);
    await outgoing.getByRole('checkbox').check();
    await reporter.getByRole('button', { name: 'Submit selected', exact: true }).click();
    await expect(outgoing.getByText('Submitted', { exact: true })).toBeVisible();
    await expect(incoming.getByText('Submitted', { exact: true })).toBeVisible();

    const outgoingReview = records.getByRole('row', { name: /Reallocation out.*Atlas.*Testing/ });
    const incomingReview = records.getByRole('row', {
      name: /Reallocation in.*Mentoring.*Coaching/,
    });
    await reviewer.goto(laterReviews);
    await expectScreen(reviewer, laterReviews, outgoingReview);
    await outgoingReview.getByRole('button', { name: 'Atlas', exact: true }).click();
    await reviewAdjustment.getByRole('button', { name: 'Approve', exact: true }).click();
    await expect(
      outgoingReview.getByText('Waiting for other project', { exact: true }),
    ).toBeVisible();
    await expect(outgoingReview.getByRole('checkbox')).toHaveCount(0);
    await expect(incomingReview.getByText('Submitted', { exact: true })).toBeVisible();
    await reviewer.screenshot({
      path: testInfo.outputPath('reallocation-project-waiting.png'),
      animations: 'disabled',
    });

    await incomingReview.getByRole('button', { name: 'Mentoring', exact: true }).click();
    await reviewAdjustment
      .getByRole('button', { name: 'Return for correction', exact: true })
      .click();
    const transferReturnReason = 'Move only the coaching follow-up.';
    await reviewAdjustment.getByLabel('Reason', { exact: true }).fill(transferReturnReason);
    await reviewAdjustment
      .getByRole('button', { name: 'Return for correction', exact: true })
      .click();
    await expect(incomingReview).toHaveCount(0);
    await expect(outgoingReview).toHaveCount(0);

    await reporter.reload();
    await expectScreen(reporter, laterMonth, outgoing);
    await expect(outgoing.getByText('Returned for correction', { exact: true })).toBeVisible();
    await expect(incoming.getByText('Returned for correction', { exact: true })).toBeVisible();
    await incoming.getByRole('button', { name: 'Mentoring', exact: true }).click();
    const returnEditor = reporter.getByRole('dialog', { name: 'Edit reallocation', exact: true });
    await expect(returnEditor.getByText(transferReturnReason, { exact: true })).toBeVisible();
    await returnEditor.getByLabel('Hours to move', { exact: true }).fill('1.5');
    await returnEditor.getByRole('button', { name: 'Save correction', exact: true }).click();
    await expectSaved(reporter);
    await outgoing.getByRole('checkbox').check();
    await reporter.getByRole('button', { name: 'Submit selected', exact: true }).click();
    await expect(incoming.getByText('Submitted', { exact: true })).toBeVisible();

    await reviewer.reload();
    await expectScreen(reviewer, laterReviews, outgoingReview);
    await expect(outgoingReview.getByText('Submitted', { exact: true })).toBeVisible();
    await outgoingReview.getByRole('checkbox').check();
    await incomingReview.getByRole('checkbox').check();
    await reviewer.getByRole('button', { name: 'Approve selected (2)', exact: true }).click();
    await expect(outgoingReview.getByText('Reallocation applied', { exact: true })).toBeVisible();
    await expect(incomingReview.getByText('Reallocation applied', { exact: true })).toBeVisible();

    await reporter.reload();
    await expectScreen(reporter, laterMonth, outgoing);
    await expect(outgoing.getByRole('cell', { name: '-1.5', exact: true })).toBeVisible();
    await expect(incoming.getByRole('cell', { name: '+1.5', exact: true })).toBeVisible();
    await expect(incoming.getByText('Reallocation applied', { exact: true })).toBeVisible();
    await reporter.screenshot({
      path: testInfo.outputPath('reallocation-project-applied.png'),
      animations: 'disabled',
    });

    await draftTransfer(
      'Atlas',
      'Development',
      '1',
      'Move hours to the development article.',
      'reallocation-article-editor.png',
    );
    const articleOutgoing = outgoing.filter({
      has: reporter.getByRole('cell', { name: '-1', exact: true }),
    });
    const articleIncoming = myEntries.getByRole('row', {
      name: /Reallocation in.*Atlas.*Development/,
    });
    await articleOutgoing.getByRole('checkbox').check();
    await reporter.getByRole('button', { name: 'Submit selected', exact: true }).click();
    await expect(articleIncoming.getByText('Submitted', { exact: true })).toBeVisible();

    await reviewer.reload();
    const articleReview = records.getByRole('row', { name: /Reallocation in.*Atlas.*Development/ });
    await expectScreen(reviewer, laterReviews, articleReview);
    await articleReview.getByRole('button', { name: 'Atlas', exact: true }).click();
    await reviewAdjustment.getByRole('button', { name: 'Approve', exact: true }).click();
    await expect(articleReview.getByText('Reallocation applied', { exact: true })).toBeVisible();
    await expect(
      outgoingReview
        .filter({ has: reviewer.getByRole('cell', { name: '-1', exact: true }) })
        .getByText('Reallocation applied', { exact: true }),
    ).toBeVisible();

    await reporter.reload();
    await expectScreen(reporter, laterMonth, articleIncoming);
    await expect(articleIncoming.getByText('Reallocation applied', { exact: true })).toBeVisible();
    await reporter.screenshot({
      path: testInfo.outputPath('reallocation-article-applied.png'),
      animations: 'disabled',
    });
  },
);

advanceOvertimeTest(
  'an employee applies advance overtime approved by the designated approver',
  async ({ reporting }, testInfo) => {
    const {
      today,
      reviewer,
      reporter,
      employee,
      organizationApi,
      headers,
      extraAttributions,
      timeReporting,
      reviewsPath,
    } = reporting;

    const myEntries = reporter.getByRole('table', { name: 'My time entries', exact: true });
    const ownOvertime = reporter.getByRole('table', { name: 'Overtime requests', exact: true });
    const approvalQueue = reviewer.getByRole('table', { name: 'Overtime requests', exact: true });
    const overtimeDecision = reviewer.getByRole('dialog', {
      name: 'Overtime request details',
      exact: true,
    });
    const requestEditor = reporter.getByRole('dialog', { name: 'Request overtime', exact: true });
    const overtimeTab = reporter.getByRole('tab', { name: 'Overtime', exact: true });
    const targetMonth = today.slice(0, 7) + '-01';
    const laterMonth = `${timeReporting}?month=${targetMonth}`;
    const laterReviews = `${reviewsPath}?month=${targetMonth}&tab=entries`;
    await setLowWeeklyTarget(reviewer, organizationApi, headers);
    await reporter.goto(laterMonth);
    await expectScreen(reporter, laterMonth, overtimeTab);
    await overtimeTab.click();
    const startPlan = reporter.getByRole('button', {
      name: 'Request planned overtime',
      exact: true,
    });
    await reporter.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(reporter);
    await startPlan.click();
    const plannedEditor = reporter.getByRole('dialog', {
      name: 'Request planned overtime',
      exact: true,
    });
    await expect(plannedEditor.getByLabel('Planned work date', { exact: true })).toHaveValue(today);
    const plannedProject = plannedEditor.getByRole('combobox', { name: 'Project', exact: true });
    await plannedProject.click();
    await chooseOption(
      plannedProject,
      reporter.getByRole('option', { name: 'Atlas', exact: true }),
    );
    await plannedEditor.getByLabel('Overtime hours', { exact: true }).fill('4');
    await plannedEditor
      .getByLabel('Description (optional)', { exact: true })
      .fill('Production rollout after the support window.');
    await reporter.screenshot({
      path: testInfo.outputPath('employee-planned-overtime-mobile.png'),
      animations: 'disabled',
    });
    await reporter.setViewportSize({ width: 1440, height: 1000 });
    await reporter.screenshot({
      path: testInfo.outputPath('employee-planned-overtime-request.png'),
      animations: 'disabled',
    });
    await plannedEditor.getByRole('button', { name: 'Send overtime request', exact: true }).click();
    const ownPlan = ownOvertime.getByRole('row', { name: /Atlas.*Planned overtime/ });
    await expect(ownPlan.getByText('Awaiting authorization', { exact: true })).toBeVisible();

    await reviewer.goto(laterReviews);
    const approvalsTab = reviewer.getByRole('tab', { name: 'Overtime approvals', exact: true });
    await expectScreen(reviewer, laterReviews, approvalsTab);
    await approvalsTab.click();
    const planInQueue = approvalQueue.getByRole('row', {
      name: /Riley Chen.*Atlas.*Planned overtime/,
    });
    await planInQueue.getByRole('button', { name: 'Atlas', exact: true }).click();
    await expect(overtimeDecision.getByText('Planned work date', { exact: true })).toBeVisible();
    await expect(
      overtimeDecision.getByText('Production rollout after the support window.', { exact: true }),
    ).toBeVisible();
    await overtimeDecision
      .getByLabel('Decision note', { exact: true })
      .fill('Approved for the rollout.');
    await reviewer.screenshot({
      path: testInfo.outputPath('project-planned-overtime-decision.png'),
      animations: 'disabled',
    });
    await overtimeDecision.getByRole('button', { name: 'Authorize overtime', exact: true }).click();
    await expect(overtimeDecision).toBeHidden();
    await expect(planInQueue.getByText('Overtime authorized', { exact: true })).toBeVisible();

    await reporter.reload();
    await expectScreen(reporter, `${laterMonth}&section=overtime`, overtimeTab);
    await expect(overtimeTab).toHaveAttribute('aria-selected', 'true');
    await expect(ownPlan.getByText('Approved for the rollout.', { exact: true })).toBeVisible();
    await reporter.screenshot({
      path: testInfo.outputPath('employee-planned-overtime-approved.png'),
      animations: 'disabled',
    });

    // Cover the weekly target before reporting the hours under the advance approval.
    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      today,
      1,
      extraAttributions.get('Mentoring/Coaching')!,
      true,
    );
    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      today,
      4,
      extraAttributions.get('Atlas/Testing')!,
      true,
    );
    await reporter.reload();
    await expectScreen(reporter, `${laterMonth}&section=overtime`, overtimeTab);
    await expect(overtimeTab).toHaveAttribute('aria-selected', 'true');
    await reporter.getByRole('button', { name: 'Request overtime', exact: true }).click();
    const actualEntry = requestEditor.getByRole('combobox', {
      name: 'Reported work entry',
      exact: true,
    });
    await actualEntry.click();
    await chooseOption(
      actualEntry,
      reporter.getByRole('option', { name: /Atlas \/ Testing · up to 4 h/ }),
    );
    const authorization = requestEditor.getByRole('combobox', {
      name: 'Authorization',
      exact: true,
    });
    await authorization.click();
    await chooseOption(
      authorization,
      reporter.getByRole('option', { name: /^Use advance approval · 4 h available/ }),
    );
    await requestEditor.getByLabel('Overtime hours', { exact: true }).fill('4');
    await reporter.screenshot({
      path: testInfo.outputPath('employee-apply-advance-overtime.png'),
      animations: 'disabled',
    });
    await requestEditor
      .getByRole('button', { name: 'Apply advance approval', exact: true })
      .click();
    await expect(
      ownOvertime
        .getByRole('row', { name: /Atlas.*Covered by advance approval/ })
        .getByText('Overtime authorized', { exact: true }),
    ).toBeVisible();

    await reporter.getByRole('tab', { name: 'My time', exact: true }).click();
    await expect(
      myEntries.getByRole('row', { name: /Atlas.*Testing.*4.*Submitted/ }),
    ).toBeVisible();
  },
);

test('employee AI drafts can be refined, applied selectively and submitted separately', async ({
  page: employee,
  browser,
}, testInfo) => {
  await employee.goto('/');
  await register(employee, `draft-time-${Date.now()}`);
  const slug = await createOrganization(employee, 'Time Drafting Studio');
  const organizationApi = `/api/organizations/${slug}`;
  const session = await getSession(employee);
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  for (const permission of [
    'projects.catalogue.manage',
    'projects.assignments.manage',
    'personnel.people.manage',
    'personnel.people.link-accounts',
  ]) {
    await expect(
      await employee.request.put(`${organizationApi}/business-grants/${session.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }
  const personId = await linkPerson(
    employee,
    organizationApi,
    headers,
    'Riley Chen',
    session.user.id,
  );
  const today = new Date().toISOString().slice(0, 10);
  for (const [name, article] of [
    ['Atlas', 'Testing'],
    ['Mentoring', 'Coaching'],
  ]) {
    const project = await employee.request.post(`${organizationApi}/projects`, {
      headers,
      data: { name, customerAccountId: null },
    });
    await expect(project).toBeOK();
    const { id } = (await project.json()) as Schema['Project'];
    const path = `${organizationApi}/projects/${id}`;
    await expect(
      await employee.request.post(`${path}/articles`, { headers, data: { name: article } }),
    ).toBeOK();
    await expect(
      await employee.request.post(`${path}/assignments`, {
        headers,
        data: { personId, responsibility: 'Developer', startsOn: today, endsOn: null },
      }),
    ).toBeOK();
    await expect(
      await employee.request.put(`${path}/time-report-reviewer`, {
        headers,
        data: { personId, expectedPersonId: null },
      }),
    ).toBeOK();
  }
  await fundOrganization(browser, slug);
  const reporting = `${employeeOrigin}/organizations/${slug}/time-reporting`;
  await employee.setViewportSize({ width: 1440, height: 1050 });
  await employee.goto(reporting);
  const launch = employee.getByRole('button', { name: 'Draft time with AI', exact: true });
  await expectScreen(employee, reporting, launch);
  await launch.click();
  const assistant = employee.getByRole('dialog', { name: 'Draft time with AI', exact: true });
  const instructions = assistant.getByRole('textbox', { name: 'Instructions', exact: true });
  await instructions.fill(
    'Today I spent 2 hours testing on Atlas and 1 hour coaching on Mentoring.',
  );
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  const preview = assistant.getByRole('group', { name: 'Proposed time entries', exact: true });
  await expect(preview.getByRole('checkbox', { name: /Atlas.*Testing.*2 h/ })).toBeVisible();
  await expect(preview.getByRole('checkbox', { name: /Mentoring.*Coaching.*1 h/ })).toBeVisible();
  const month = `${today.slice(0, 7)}-01`;
  const monthPath = `${organizationApi}/time-reporting/months/${month}`;
  const beforeApply = await employee.request.get(monthPath);
  await expect(beforeApply).toBeOK();
  expect(((await beforeApply.json()) as Schema['TimeReportingMonth']).entries).toHaveLength(0);

  await employee.reload();
  await expectScreen(employee, reporting, launch);
  await launch.click();
  await expect(preview.getByRole('checkbox', { name: /Atlas.*Testing.*2 h/ })).toBeVisible();
  await instructions.fill('Change Atlas to 90 minutes. Keep Mentoring.');
  await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
  const atlasSuggestion = preview.getByRole('checkbox', { name: /Atlas.*Testing.*1\.5 h/ });
  await expect(atlasSuggestion).toBeVisible();
  await atlasSuggestion.check();
  await employee.screenshot({
    path: testInfo.outputPath('time-entry-ai-proposal.png'),
    animations: 'disabled',
  });
  await employee.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(employee);
  await employee.screenshot({
    path: testInfo.outputPath('time-entry-ai-mobile.png'),
    animations: 'disabled',
  });
  await employee.setViewportSize({ width: 1440, height: 1050 });
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(assistant).toBeHidden();

  const entries = employee.getByRole('table', { name: 'My time entries', exact: true });
  const atlas = entries.getByRole('row', { name: /Atlas.*Testing/ });
  await expect(atlas.getByText('Draft', { exact: true })).toBeVisible();
  await expect(entries.getByRole('row', { name: /Mentoring/ })).toHaveCount(0);
  await employee.screenshot({
    path: testInfo.outputPath('time-entry-ai-applied.png'),
    animations: 'disabled',
  });
  await atlas.getByRole('button', { name: 'Atlas', exact: true }).click();
  const editor = employee.getByRole('dialog', { name: 'Edit time entry', exact: true });
  await editor.getByLabel('Hours', { exact: true }).fill('1.75');
  await editor.getByRole('button', { name: 'Save draft', exact: true }).click();
  await expectSaved(employee);
  await atlas.getByRole('checkbox').check();
  await employee.getByRole('button', { name: 'Submit selected', exact: true }).click();
  await expect(atlas.getByText('Submitted', { exact: true })).toBeVisible();
  await expect(atlas.getByRole('cell', { name: '1.75', exact: true })).toBeVisible();
  await employee.screenshot({
    path: testInfo.outputPath('time-entry-ai-submitted.png'),
    animations: 'disabled',
  });
});
