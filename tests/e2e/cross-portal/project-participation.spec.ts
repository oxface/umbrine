import type { components } from '../../../packages/api-client/src/generated/api';
import { employeeOrigin, projectsOrigin } from '../environment';
import { expect, newAppContext, test, type Locator, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { readMail } from '../mail';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen } from '../readiness';

type Schema = components['schemas'];

async function body<T>(response: Awaited<ReturnType<Page['request']['get']>>): Promise<T> {
  await expect(response).toBeOK();
  return response.json() as Promise<T>;
}

async function choose(field: Locator, name: string) {
  await field.click();
  await chooseOption(field, field.page().getByRole('option', { name, exact: true }));
}

test('team and requested assignments remain reportable through independent project and account endings', async ({
  page,
  browser,
}, testInfo) => {
  test.slow();
  const stamp = Date.now();
  const workDate = new Date().toISOString().slice(0, 10);
  const nextDay = new Date(Date.now() + 86_400_000).toISOString().slice(0, 10);
  await page.goto('/');
  const ownerUsername = `project-owner-${stamp}`;
  await register(page, ownerUsername, `${ownerUsername}@example.test`, {
    first: 'Jamie',
    last: 'Rivera',
  });
  const slug = await createOrganization(page, 'Northstar Studio');
  const api = `/api/organizations/${slug}`;
  const owner = await body<Schema['SessionResponse']>(await page.request.get('/api/session'));
  const headers = { 'X-CSRF-TOKEN': owner.csrfToken };
  const projectsArea = `${projectsOrigin}/organizations/${slug}`;
  const timeArea = `${employeeOrigin}/organizations/${slug}/time-reporting?month=${workDate.slice(0, 7)}`;
  const write = (path: string, data: unknown) =>
    page.request.post(`${api}${path}`, { headers, data });

  for (const permission of [
    'projects.catalogue.manage',
    'projects.assignments.manage',
    'personnel.people.manage',
    'personnel.people.link-accounts',
  ]) {
    await expect(
      await page.request.put(`${api}/business-grants/${owner.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }

  const employeeContext = await newAppContext(browser);
  try {
    const employee = await employeeContext.newPage();
    const username = `project-reporter-${stamp}`;
    const email = `${username}@example.test`;
    await page.getByRole('tab', { name: 'Membership', exact: true }).click();
    await page.getByLabel('Recipient email').fill(email);
    await page.getByRole('button', { name: 'Send invitation', exact: true }).click();
    const invitation = page.getByLabel('Invitation link', { exact: true });
    await expect(invitation).toBeVisible();
    await employee.goto(await invitation.inputValue());
    await register(employee, username, email, { first: 'Riley', last: 'Chen' });
    await employee.getByRole('button', { name: 'Accept invitation', exact: true }).click();
    await expect(
      employee.getByRole('link', { name: 'Open organization', exact: true }),
    ).toBeVisible();
    const reporter = await body<Schema['SessionResponse']>(
      await employee.request.get('/api/session'),
    );

    async function createPerson(displayName: string, userId?: string) {
      const draft = await body<Schema['PersonDetail']>(
        await write('/personnel/people', {
          displayName,
          contactEmail: null,
        }),
      );
      const path = `/personnel/people/${draft.slug}`;
      const person = await body<Schema['PersonDetail']>(
        await write(`${path}/apply`, { expectedVersion: draft.version }),
      );
      if (userId) {
        await expect(
          await page.request.put(`${api}${path}/account`, {
            headers,
            data: { userId, expectedVersion: person.version },
          }),
        ).toBeOK();
      }
      return person.id;
    }

    const riley = await createPerson('Riley Chen', reporter.user.id);
    const alex = await createPerson('Alex Silva');
    const morgan = await createPerson('Morgan Vale');
    const account = await body<Schema['CustomerAccount']>(
      await write('/projects/customer-accounts', { name: 'Northstar' }),
    );
    const atlas = await body<Schema['Project']>(
      await write('/projects', { name: 'Atlas', customerAccountId: account.id }),
    );
    const boreal = await body<Schema['Project']>(
      await write('/projects', { name: 'Boreal', customerAccountId: account.id }),
    );
    await expect(await write(`/projects/${atlas.id}/articles`, { name: 'Interviewing' })).toBeOK();
    const team = await body<Schema['ProjectTeam']>(
      await write('/projects/teams', { name: 'Platform Engineering' }),
    );
    for (const personId of [riley, alex, morgan]) {
      await expect(
        await page.request.put(`${api}/projects/teams/${team.id}/members/${personId}`, { headers }),
      ).toBeOK();
    }
    await expect(
      await page.request.put(`${api}/projects/${atlas.id}/teams/${team.id}`, { headers }),
    ).toBeOK();

    const accountUrl = `${projectsArea}/customer-accounts/${account.id}`;
    await page.goto(accountUrl);
    const closeAccount = page.getByRole('button', { name: 'Close customer account', exact: true });
    await expectScreen(page, accountUrl, closeAccount);
    await expect(closeAccount).toBeDisabled();

    const assignmentsUrl = `${projectsArea}/projects/${atlas.id}?tab=assignments`;
    await page.goto(assignmentsUrl);
    const bulkStart = page.getByRole('button', { name: 'Assign team members', exact: true });
    await expectScreen(page, assignmentsUrl, bulkStart);
    await bulkStart.click();
    const bulk = page.getByRole('dialog', { name: 'Assign team members', exact: true });
    await bulk.getByRole('checkbox', { name: 'Alex Silva', exact: true }).check();
    await bulk.getByRole('checkbox', { name: 'Morgan Vale', exact: true }).check();
    await bulk
      .getByRole('textbox', { name: 'Project responsibility', exact: true })
      .fill('Delivery');
    await bulk.getByLabel('Start date', { exact: true }).fill(workDate);
    await page.screenshot({ path: testInfo.outputPath('bulk-team-assignments.png') });
    await bulk.getByRole('button', { name: 'Add 2 assignments', exact: true }).click();
    await expect(bulk).toBeHidden();
    const assignmentTable = page.getByRole('table', { name: 'Assignments', exact: true });
    await expect(
      assignmentTable.getByRole('cell', { name: 'Alex Silva', exact: true }),
    ).toBeVisible();
    await expect(
      assignmentTable.getByRole('cell', { name: 'Morgan Vale', exact: true }),
    ).toBeVisible();
    await expect(
      assignmentTable.getByRole('cell', { name: 'Riley Chen', exact: true }),
    ).toHaveCount(0);

    await employee.goto(timeArea);
    const requests = employee.getByRole('tab', { name: 'Assignment requests', exact: true });
    await expectScreen(employee, /\/time-reporting/, requests);
    const employeeQueue = await employee.request.get(`${api}/projects/assignment-requests`);
    expect(employeeQueue.status()).toBe(403);
    await requests.click();
    await employee.getByRole('button', { name: 'New assignment request', exact: true }).click();
    const request = employee.getByRole('dialog', { name: 'New assignment request', exact: true });
    await request.getByLabel('Work date', { exact: true }).fill(workDate);
    await request
      .getByLabel('Work description', { exact: true })
      .fill('Interviewed a candidate for two hours');
    await employee.screenshot({ path: testInfo.outputPath('employee-assignment-request.png') });
    await request.getByRole('button', { name: 'Send request', exact: true }).click();
    await expect(request).toBeHidden();
    await expect(employee.getByText('Pending', { exact: true })).toBeVisible();

    const notificationsUrl = `${employeeOrigin}/organizations/${slug}/notifications`;
    await page.goto(notificationsUrl);
    const requestNotice = page.getByRole('link', { name: 'Open assignment request', exact: true });
    await expectScreen(page, notificationsUrl, requestNotice);
    const queueLink = await requestNotice.getAttribute('href');
    expect(queueLink).toMatch(/\/assignment-requests\?request=[a-f0-9-]{36}$/);
    const requestMail = await readMail(
      page,
      `${ownerUsername}@example.test`,
      /^Project assignment requested$/,
      queueLink!,
    );
    expect(requestMail.Text).not.toContain('Interviewed a candidate');
    await page.screenshot({
      path: testInfo.outputPath('assignment-request-notification.png'),
      animations: 'disabled',
    });
    await requestNotice.click();
    const decision = page.getByRole('dialog', { name: 'Review request', exact: true });
    await expectScreen(page, /\/assignment-requests/, decision);
    await choose(decision.getByRole('combobox', { name: 'Project name', exact: true }), 'Atlas');
    await decision.getByLabel('Project responsibility', { exact: true }).fill('Interview');
    await page.screenshot({ path: testInfo.outputPath('coordinator-assignment-request.png') });
    await decision.getByRole('button', { name: 'Add assignment', exact: true }).click();
    await expect(decision).toBeHidden();
    const requestHistory = page.getByRole('tab', { name: 'Request history', exact: true });
    await expectScreen(page, `${projectsArea}/assignment-requests`, requestHistory);
    await requestHistory.click();
    await expect(
      page
        .getByRole('table', { name: 'Request history', exact: true })
        .getByText('Assigned', { exact: true }),
    ).toBeVisible();

    await employee.goto(notificationsUrl);
    const decisionLink = employee.getByRole('link', {
      name: 'Open assignment request',
      exact: true,
    });
    await expectScreen(employee, notificationsUrl, decisionLink);
    await expect(
      employee.getByText('Project assignment request approved', { exact: true }),
    ).toBeVisible();
    const decisionHref = await decisionLink.getAttribute('href');
    await readMail(employee, email, /^Project assignment request approved$/, decisionHref!);
    await employee.screenshot({
      path: testInfo.outputPath('assignment-decision-notification.png'),
      animations: 'disabled',
    });
    await decisionLink.click();
    await expectScreen(employee, /\/time-reporting/, requests);
    await expect(requests).toHaveAttribute('aria-selected', 'true');
    await expect(
      employee
        .getByRole('table', { name: 'Request history', exact: true })
        .getByText('Assigned', { exact: true }),
    ).toBeVisible();
    await employee.getByRole('tab', { name: 'My time', exact: true }).click();
    await employee.getByRole('button', { name: 'New time entry', exact: true }).click();
    const entry = employee.getByRole('dialog', { name: 'New time entry', exact: true });
    await entry.getByLabel('Work date', { exact: true }).fill(workDate);
    await entry.getByLabel('Hours', { exact: true }).fill('2');
    await choose(entry.getByRole('combobox', { name: 'Project', exact: true }), 'Atlas');
    await choose(
      entry.getByRole('combobox', { name: 'Reporting article', exact: true }),
      'Interviewing',
    );
    await entry.getByRole('button', { name: 'Save draft', exact: true }).click();
    await expectSaved(employee);

    const projectUrl = `${projectsArea}/projects/${atlas.id}`;
    await page.goto(projectUrl);
    const complete = page.getByRole('button', { name: 'Complete project', exact: true });
    await expectScreen(page, projectUrl, complete);
    await complete.click();
    const ending = page.getByRole('dialog', { name: 'Complete project', exact: true });
    await ending.getByLabel('End date', { exact: true }).fill(workDate);
    await ending.getByRole('button', { name: 'Review assignment endings', exact: true }).click();
    const endings = ending.getByRole('table', { name: 'Assignments to end', exact: true });
    await expect(endings.getByRole('cell', { name: 'Alex Silva', exact: true })).toBeVisible();
    await expect(endings.getByRole('cell', { name: 'Morgan Vale', exact: true })).toBeVisible();
    await expect(endings.getByRole('cell', { name: 'Riley Chen', exact: true })).toHaveCount(0);
    await page.screenshot({ path: testInfo.outputPath('project-completion-preview.png') });
    await ending.getByRole('button', { name: 'Confirm completion', exact: true }).click();
    await expect(ending).toBeHidden();
    await expect(
      page
        .getByRole('region', { name: 'Project status', exact: true })
        .getByText('Completed', { exact: true }),
    ).toBeVisible();

    const borealUrl = `${projectsArea}/projects/${boreal.id}`;
    await page.goto(borealUrl);
    const cancel = page.getByRole('button', { name: 'Cancel project', exact: true });
    await expectScreen(page, borealUrl, cancel);
    await cancel.click();
    const cancellation = page.getByRole('dialog', { name: 'Cancel project', exact: true });
    await cancellation.getByLabel('End date', { exact: true }).fill(workDate);
    await cancellation
      .getByRole('textbox', { name: 'Cancellation reason', exact: true })
      .fill('Customer cancelled the launch');
    await cancellation
      .getByRole('button', { name: 'Review assignment endings', exact: true })
      .click();
    await cancellation.getByRole('button', { name: 'Confirm cancellation', exact: true }).click();
    await expect(cancellation).toBeHidden();
    const status = page.getByRole('region', { name: 'Project status', exact: true });
    await expect(status.getByText('Cancelled', { exact: true })).toBeVisible();
    await expect(status.getByText('Customer cancelled the launch', { exact: true })).toBeVisible();

    await page.goto(accountUrl);
    await expectScreen(page, accountUrl, closeAccount);
    await closeAccount.click();
    await page.getByRole('button', { name: 'Confirm account closure', exact: true }).click();
    await expect(
      page
        .getByRole('region', { name: 'Account status', exact: true })
        .getByText('Closed', { exact: true }),
    ).toBeVisible();
    await page.screenshot({ path: testInfo.outputPath('customer-account-closed.png') });

    await employee.reload();
    const time = employee.getByRole('table', { name: 'My time entries', exact: true });
    await expectScreen(employee, /\/time-reporting/, time);
    await expect(time.getByText('Interviewing', { exact: true })).toBeVisible();
    const historical = await body<Schema['Project'][]>(
      await employee.request.get(`${api}/projects/mine?workDate=${workDate}`),
    );
    expect(historical.map(({ id }) => id)).toEqual([atlas.id]);
    expect(
      await body<Schema['Project'][]>(
        await employee.request.get(`${api}/projects/mine?workDate=${nextDay}`),
      ),
    ).toEqual([]);
    await employee.setViewportSize({ width: 390, height: 844 });
    await requests.click();
    await expectNoHorizontalOverflow(employee);
    await employee.screenshot({
      path: testInfo.outputPath('employee-assignment-request-mobile.png'),
    });
  } finally {
    await employeeContext.close();
  }
});
