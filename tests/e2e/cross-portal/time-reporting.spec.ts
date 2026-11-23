import type { components } from '../../../packages/api-client/src/generated/api';
import { employeeOrigin, projectsOrigin } from '../environment';
import { expect, newAppContext, test, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, closePopup, expectSaved, expectScreen, openPopup } from '../readiness';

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

async function prepareEntry(
  reporter: Page,
  session: Schema['SessionResponse'],
  organizationApi: string,
  workDate: string,
  hours: number,
  attribution: { projectId: string; articleId: string },
  submit = false,
) {
  const month = workDate.slice(0, 7) + '-01';
  const monthApi = `${organizationApi}/time-reporting/months/${month}`;
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const created = await reporter.request.post(`${monthApi}/entries`, {
    headers,
    data: { workDate, hours, ...attribution, isProvisional: false },
  });
  await expect(created).toBeOK();
  if (submit) {
    const entry = (await created.json()) as Schema['TimeEntry'];
    await expect(
      await reporter.request.post(`${monthApi}/submit`, {
        headers,
        data: { entries: [{ entryId: entry.id, expectedVersion: entry.version }] },
      }),
    ).toBeOK();
  }
}

test('an employee corrects returned project time and the designated reviewer approves it', async ({
  page: reviewer,
  browser,
}, testInfo) => {
  test.slow();
  const stamp = Date.now();
  const today = new Date(stamp).toISOString().slice(0, 10);
  const previous = new Date(stamp);
  previous.setUTCDate(0);
  const previousWorkDate = previous.toISOString().slice(0, 10);
  const reporterContext = await newAppContext(browser);
  try {
    await reviewer.goto('/');
    await register(reviewer, `time-reviewer-${stamp}`);
    const organizationName = 'Time Reporting Studio';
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
    const extraAttributions = new Map<string, { projectId: string; articleId: string }>();
    for (const name of ['Boreal', 'Atlas', 'Mentoring']) {
      const created = await reviewer.request.post(projectsApi, {
        headers,
        data: { name, customerAccountId: null },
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
        extraAttributions.set(articleName, { projectId: project.id, articleId: article.id });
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
            data: { personId: reviewerPersonId, expectedPersonId: null },
          }),
        ).toBeOK();
      }
    }

    for (const permission of ['projects.catalogue.manage', 'projects.assignments.manage']) {
      await expect(
        await reviewer.request.put(`${organizationApi}/business-grants/${owner.user.id}`, {
          headers,
          data: { permission, isGranted: false, expectedVersion: grantVersions.get(permission)! },
        }),
      ).toBeOK();
    }
    expect((await reviewer.request.get(`${projectsApi}/catalogue`)).status()).toBe(403);

    const employeeArea = `${employeeOrigin}/organizations/${slug}`;
    const projectsArea = `${projectsOrigin}/organizations/${slug}`;
    const timeReporting = `${employeeArea}/time-reporting`;
    const reviewsPath = `${projectsArea}/reviews`;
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
    await expectScreen(reviewer, reviewsPath, reviewHeading);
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
    const reviewUrl = `${reviewsPath}?month=${month}`;
    await reviewer.goto(`${timeReporting}?view=reviews&month=${month}`);
    await expectScreen(reviewer, reviewUrl, reviewHeading);
    await expect(reviewer.getByText(/There are no submitted or approved entries/)).toBeVisible();

    await myEntries.getByRole('checkbox', { name: /^Select Atlas/ }).check();
    await reporter.getByRole('button', { name: 'Submit selected', exact: true }).click();
    await expect(myEntries.locator('tbody').getByText('Submitted', { exact: true })).toBeVisible();
    await reporter.screenshot({ path: testInfo.outputPath('time-entry-submitted.png') });

    await reviewer.reload();
    const records = reviewer.getByRole('table', { name: 'Project time reports', exact: true });
    await expectScreen(reviewer, reviewUrl, records);
    await expect(records.getByRole('cell', { name: 'Riley Chen', exact: true })).toBeVisible();
    await records.getByRole('button', { name: 'Atlas', exact: true }).click();
    const review = reviewer.getByRole('dialog', { name: 'Entry details', exact: true });
    await expect(review.getByRole('button', { name: 'Approve', exact: true })).toBeVisible();
    await reviewer.screenshot({ path: testInfo.outputPath('time-review.png') });

    const correction = 'Please exclude the half-hour break.';
    await review.getByRole('button', { name: 'Return for correction', exact: true }).click();
    await review.getByLabel('Reason', { exact: true }).fill(correction);
    await review.getByRole('button', { name: 'Return for correction', exact: true }).click();
    await expect(review).toBeHidden();

    await reporter.reload();
    await expectScreen(reporter, timeReporting, myEntries);
    await expect(
      myEntries.locator('tbody').getByText('Returned for correction', { exact: true }),
    ).toBeVisible();
    await myEntries.getByRole('button', { name: 'Atlas', exact: true }).click();
    const edit = reporter.getByRole('dialog', { name: 'Edit time entry', exact: true });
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

    await reporter.reload();
    await expectScreen(reporter, timeReporting, myEntries);
    await expect(myEntries.locator('tbody').getByText('Approved', { exact: true })).toBeVisible();
    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      previousWorkDate,
      1.5,
      extraAttributions.get('Testing')!,
      true,
    );
    await prepareEntry(
      reporter,
      employee,
      organizationApi,
      today,
      0.75,
      extraAttributions.get('Coaching')!,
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
    await expect
      .poll(async () => {
        const boxes = await Promise.all([
          filters.getByRole('combobox', { name: 'Time span', exact: true }).boundingBox(),
          filters.getByRole('combobox', { name: 'Project', exact: true }).boundingBox(),
          filters.getByRole('combobox', { name: 'Reporting article', exact: true }).boundingBox(),
          filters.getByLabel('From date', { exact: true }).boundingBox(),
          filters.getByLabel('To date', { exact: true }).boundingBox(),
          filters.getByRole('button', { name: 'Apply dates', exact: true }).boundingBox(),
        ]);
        const top = boxes.map((box) => (box ? box.y + box.height / 2 : Number.NaN));
        return Math.max(...top) - Math.min(...top);
      })
      .toBeLessThanOrEqual(2);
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
  } finally {
    await reporterContext.close();
  }
});
