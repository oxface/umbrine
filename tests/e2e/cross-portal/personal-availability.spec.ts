import type { components } from '../../../packages/api-client/src/generated/api';
import { employeeOrigin, organizationOrigin } from '../environment';
import { expect, newAppContext, test, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen, openPopup } from '../readiness';
import { chooseLeaveOption, linkEmployee, session } from './leave-fixtures';

type Schema = components['schemas'];

const privateNote = 'Private handover and travel details.';
const employeeName = 'Riley Chen';

test('Availability follows leave and sickness and shares only permitted calendar dates', async ({
  page: owner,
  browser,
}, info) => {
  test.setTimeout(150_000);
  const stamp = Date.now();
  const requester = await newAppContext(browser, {
    timezoneId: 'America/Los_Angeles',
    viewport: { width: 1440, height: 960 },
  });
  const colleague = await newAppContext(browser, {
    timezoneId: 'Asia/Tokyo',
    viewport: { width: 1440, height: 960 },
  });

  try {
    await owner.goto(organizationOrigin);
    await register(owner, `availability-owner-${stamp}`, undefined, {
      first: 'Morgan',
      last: 'Lee',
    });
    const slug = await createOrganization(owner, 'Aster Studio');
    const api = `${organizationOrigin}/api/organizations/${slug}`;
    const ownerSession = await session(owner);
    const headers = { 'X-CSRF-TOKEN': ownerSession.csrfToken };

    async function grant(
      userId: string,
      permission: string,
      isGranted = true,
      expectedVersion = 0,
    ) {
      await expect(
        await owner.request.put(`${api}/business-grants/${userId}`, {
          headers,
          data: { permission, isGranted, expectedVersion },
        }),
      ).toBeOK();
    }

    for (const permission of [
      'organization.structure.manage',
      'personnel.people.manage',
      'personnel.people.link-accounts',
      'personnel.people.manage-affiliations',
      'personnel.absence.approve',
    ]) {
      await grant(ownerSession.user.id, permission);
    }

    async function admit(page: Page, name: { first: string; last: string }) {
      const username = `availability-${name.first.toLowerCase()}-${stamp}`;
      const email = `${username}@example.test`;
      const invitation = await owner.request.post(`${api}/invitations`, {
        headers,
        data: { email },
      });
      await expect(invitation).toBeOK();
      const { token } = (await invitation.json()) as Schema['CreatedInvitation'];
      await page.goto(`${organizationOrigin}/invitations/${token}`);
      await register(page, username, email, name);
      await page.getByRole('button', { name: 'Accept invitation', exact: true }).click();
      await expect(
        page.getByRole('link', { name: 'Open organization', exact: true }),
      ).toBeVisible();
      return session(page);
    }

    const employee = await requester.newPage();
    const coworker = await colleague.newPage();
    const employeeSession = await admit(employee, { first: 'Riley', last: 'Chen' });
    const coworkerSession = await admit(coworker, { first: 'Alex', last: 'Patel' });
    const person = await linkEmployee(owner, api, headers, employeeSession.user.id, employeeName);
    const leavePath = `${employeeOrigin}/organizations/${slug}/leave`;
    const absences = `${api}/personnel/absences`;
    const employeeApi = `${employeeOrigin}/api/organizations/${slug}/personnel/absences`;
    const workspace = await employee.request.get(`${absences}/workspace`);
    await expect(workspace).toBeOK();
    const { today } = (await workspace.json()) as Schema['LeaveWorkspace'];
    const nextMonthDate = new Date(`${today.slice(0, 7)}-01T00:00:00Z`);
    nextMonthDate.setUTCMonth(nextMonthDate.getUTCMonth() + 1);

    const month = nextMonthDate.toISOString().slice(0, 10);
    const dateInMonth = (day: number) => `${month.slice(0, 7)}-${String(day).padStart(2, '0')}`;
    const startOn = dateInMonth(3);
    const endOn = dateInMonth(5);
    const sunday = 1 + ((7 - nextMonthDate.getUTCDay()) % 7);
    const holiday = dateInMonth(sunday + 7);
    const observed = dateInMonth(sunday + 8);
    const locationHoliday = dateInMonth(sunday + 10);

    const location = await owner.request.post(`${api}/structure/definitions`, {
      headers,
      data: { kind: 'Location', name: 'Porto', parentId: null, expectedVersion: 0 },
    });
    await expect(location).toBeOK();
    const { definitions } = (await location.json()) as Schema['OrganizationStructureWorkspace'];
    await expect(
      await owner.request.post(`${api}/personnel/people/${person.slug}/affiliations`, {
        headers,
        data: {
          definitionId: definitions[0]!.id,
          startsOn: today,
          endsOn: null,
          expectedVersion: 0,
        },
      }),
    ).toBeOK();

    const calendar = await owner.request.get(`${api}/working-calendar`);
    await expect(calendar).toBeOK();
    const { version, timeZoneId } = (await calendar.json()) as Schema['WorkingCalendar'];
    await expect(
      await owner.request.put(`${api}/working-calendar`, {
        headers,
        data: {
          expectedVersion: version,
          timeZoneId,
          workingDays: [1, 2, 3, 4, 5],
          holidays: [{ date: holiday, name: 'Foundation Day', observedOn: observed }],
        },
      }),
    ).toBeOK();
    await owner.reload();
    await owner.getByRole('tab', { name: 'Working calendar', exact: true }).click();
    const scope = owner.getByRole('combobox', { name: 'Apply holidays to', exact: true });
    await scope.click();
    await chooseOption(scope, owner.getByRole('option', { name: 'Porto', exact: true }));
    await owner.getByLabel('Holiday date', { exact: true }).fill(locationHoliday);
    await owner.getByLabel('Holiday name (optional)', { exact: true }).fill('Porto office holiday');
    await owner.getByRole('button', { name: 'Add holiday', exact: true }).click();
    await owner.getByRole('button', { name: 'Save calendar', exact: true }).click();
    await expect(owner.getByText('Calendar saved.', { exact: true })).toBeVisible();

    async function openLeave(page: Page) {
      await page.goto(leavePath);
      await expectScreen(
        page,
        leavePath,
        page.getByRole('heading', { name: 'Leave', exact: true }),
      );
    }

    const calendarTab = (page: Page) => page.getByRole('tab', { name: 'Calendar', exact: true });
    const calendarDate = (page: Page, date: string) =>
      page.getByRole('table').locator(`time[datetime="${date}"]`);
    const monthAbsences = (page: Page) =>
      page.getByRole('region', { name: 'Absences this month', exact: true });
    const colleagueView = (date: string) =>
      `${employeeApi}/availability/colleagues/${person.id}?month=${date}`;

    async function nextMonth(page: Page) {
      await page.getByRole('button', { name: 'Next month', exact: true }).click();
      await expect(calendarDate(page, month)).toBeVisible();
    }

    async function selectEmployee(page: Page) {
      const picker = page.getByRole('combobox', { name: 'Calendar for', exact: true });
      await expect(picker).toHaveValue('My availability');
      await picker.click();
      await chooseOption(picker, page.getByRole('option', { name: employeeName, exact: true }));
    }

    await openLeave(employee);
    await employee.getByRole('button', { name: 'Request leave', exact: true }).click();
    const editor = employee.getByRole('dialog');
    await editor.getByLabel('Start date', { exact: true }).fill(startOn);
    await editor.getByLabel('End date', { exact: true }).fill(endOn);
    await editor.getByLabel('Description (optional)', { exact: true }).fill(privateNote);
    const ownerName = ownerSession.user.displayName;
    const approvers = employee.getByRole('listbox');
    await openPopup(
      editor.getByRole('combobox', { name: 'Add an approver', exact: true }),
      approvers,
    );
    await approvers.getByRole('option', { name: ownerName, exact: true }).click();
    await expect(
      editor.getByRole('button', { name: `Remove ${ownerName}`, exact: true }),
    ).toBeVisible();
    await expect(approvers).toBeHidden();
    await chooseLeaveOption(employee, 'Covering colleague', ownerName);
    await editor.getByRole('button', { name: 'Request leave', exact: true }).click();
    await expectSaved(employee);

    const pendingWorkspace = await employee.request.get(`${absences}/workspace`);
    await expect(pendingWorkspace).toBeOK();
    const [leave] = ((await pendingWorkspace.json()) as Schema['LeaveWorkspace']).own;
    expect(leave?.description).toBe(privateNote);

    await calendarTab(employee).click();
    await nextMonth(employee);
    await expect(calendarDate(employee, startOn)).toContainText('Pending leave');
    await expect(calendarDate(employee, endOn)).toContainText('Pending leave');
    await expect(calendarDate(employee, holiday)).toContainText(
      'Foundation Day · Holiday on a regular day off',
    );
    await expect(calendarDate(employee, observed)).toContainText(
      'Foundation Day · Observed holiday',
    );
    await expect(calendarDate(employee, locationHoliday)).toContainText('Porto office holiday');
    await expect(monthAbsences(employee).getByText('Pending leave', { exact: true })).toBeVisible();
    await employee.screenshot({ path: info.outputPath('availability-my-pending-leave.png') });

    await openLeave(coworker);
    await calendarTab(coworker).click();
    await expect(calendarDate(coworker, today)).toBeVisible();
    await expect(coworker.getByRole('combobox', { name: 'Calendar for' })).toHaveCount(0);
    await nextMonth(coworker);
    await expect(calendarDate(coworker, locationHoliday)).not.toContainText('Porto office holiday');
    expect((await coworker.request.get(colleagueView(month))).status()).toBe(403);
    const permission = 'personnel.absence.view-availability';
    await grant(coworkerSession.user.id, permission);
    await openLeave(coworker);
    await calendarTab(coworker).click();
    await selectEmployee(coworker);
    await nextMonth(coworker);
    await expect(calendarDate(coworker, startOn)).toContainText('Pending absence');
    await expect(calendarDate(coworker, endOn)).toContainText('Pending absence');
    await expect(calendarDate(coworker, locationHoliday)).toContainText('Porto office holiday');
    const sanitized = await coworker.request.get(colleagueView(month));
    await expect(sanitized).toBeOK();
    expect(await sanitized.json()).toEqual([
      { startOn, endOn, isPending: true, isPartialDay: false },
    ]);
    expect((await coworker.request.get(`${employeeApi}/${leave!.id}`)).status()).toBe(404);
    await expect(coworker.getByText(privateNote, { exact: true })).toHaveCount(0);
    await coworker.screenshot({ path: info.outputPath('availability-coworker-pending.png') });

    await openLeave(owner);
    await owner.getByRole('tab', { name: 'Assigned actions', exact: true }).click();
    const assigned = owner.getByRole('row', { name: /Riley Chen/ });
    const decision = owner.getByRole('dialog');
    await assigned.getByRole('button').click();
    await expect(decision.getByText(privateNote, { exact: true })).toBeVisible();
    await decision.getByRole('button', { name: 'Approve leave', exact: true }).click();
    await expectSaved(owner);
    await assigned.getByRole('button').click();
    await decision.getByRole('button', { name: 'Accept coverage', exact: true }).click();
    await expectSaved(owner);

    await coworker.getByRole('button', { name: 'Today', exact: true }).click();
    await nextMonth(coworker);
    await expect(calendarDate(coworker, startOn)).toContainText('Unavailable');
    await expect(calendarDate(coworker, startOn)).not.toContainText('Pending absence');

    await openLeave(employee);
    await calendarTab(employee).click();
    await nextMonth(employee);
    await expect(calendarDate(employee, startOn)).toContainText('Confirmed leave');
    await employee.getByRole('tab', { name: 'My leave', exact: true }).click();
    await employee
      .getByRole('row', { name: /Confirmed/ })
      .getByRole('button')
      .click();
    await editor.getByRole('button', { name: 'Cancel leave', exact: true }).click();
    await editor.getByRole('button', { name: 'Confirm cancellation', exact: true }).click();
    await expectSaved(employee);

    await calendarTab(employee).click();
    await nextMonth(employee);
    await expect(monthAbsences(employee).getByText('No absences this month.')).toBeVisible();
    await coworker.getByRole('button', { name: 'Today', exact: true }).click();
    await nextMonth(coworker);
    await expect(monthAbsences(coworker).getByText('No absences this month.')).toBeVisible();

    await employee.getByRole('tab', { name: 'My leave', exact: true }).click();
    await employee.getByRole('button', { name: 'Report sickness', exact: true }).click();
    await editor.getByLabel('Start date', { exact: true }).fill(today);
    await editor.getByLabel('End date (if known)', { exact: true }).fill('');
    await editor.getByRole('button', { name: 'Report sickness', exact: true }).click();
    await expectSaved(employee);
    await calendarTab(employee).click();
    await expect(calendarDate(employee, today)).toContainText('Reported sickness');
    await expect(monthAbsences(employee).getByText(/Ongoing/)).toBeVisible();
    await nextMonth(employee);
    await expect(monthAbsences(employee).getByText('No absences this month.')).toBeVisible();

    await employee.getByRole('tab', { name: 'My leave', exact: true }).click();
    await employee
      .getByRole('row', { name: /Sickness/ })
      .getByRole('button')
      .click();
    await editor.getByRole('button', { name: 'Correct sickness report', exact: true }).click();
    await chooseLeaveOption(employee, 'Duration', 'Hours on one day');
    await editor.getByLabel('Hours', { exact: true }).fill('2.5');
    await editor.getByRole('button', { name: 'Save correction', exact: true }).click();
    await expectSaved(employee);
    await employee.setViewportSize({ width: 390, height: 844 });
    await openLeave(employee);
    await calendarTab(employee).click();
    await expect(calendarDate(employee, today)).toContainText('Reported sickness · Partial day');
    await expect(monthAbsences(employee).getByText(/2.5 hours/)).toBeVisible();
    await expectNoHorizontalOverflow(employee);
    await employee.screenshot({
      path: info.outputPath('availability-my-sickness-mobile.png'),
      fullPage: true,
    });

    await coworker.getByRole('button', { name: 'Today', exact: true }).click();
    await expect(calendarDate(coworker, today)).toContainText('Unavailable · Partial day');
    await expect(monthAbsences(coworker).getByText(/Sickness|2.5 hours|Paid/)).toHaveCount(0);
    const currentMonth = `${today.slice(0, 7)}-01`;
    const current = await coworker.request.get(colleagueView(currentMonth));
    await expect(current).toBeOK();
    expect(await current.json()).toEqual([
      { startOn: today, endOn: today, isPending: false, isPartialDay: true },
    ]);
    await coworker.screenshot({ path: info.outputPath('availability-coworker-unavailable.png') });

    await grant(coworkerSession.user.id, permission, false, 1);
    expect((await coworker.request.get(colleagueView(currentMonth))).status()).toBe(403);
    await openLeave(coworker);
    await calendarTab(coworker).click();
    await expect(calendarDate(coworker, today)).toBeVisible();
    await expect(coworker.getByRole('combobox', { name: 'Calendar for' })).toHaveCount(0);
  } finally {
    await requester.close();
    await colleague.close();
  }
});
