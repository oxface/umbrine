import { employeeOrigin, organizationOrigin } from '../environment';
import { expect, test } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { expectScreen } from '../readiness';

test('the Handbook shows the current and next working calendar saved by Organization', async ({
  page,
}, testInfo) => {
  const timeZone = 'Europe/Kyiv';
  const year = Number(
    new Intl.DateTimeFormat('en', { timeZone, year: 'numeric' }).format(new Date()),
  );
  const workingYear = `${year}-12-25`;
  const nextYear = `${year + 1}-01-01`;
  const now = new Date();
  const parts = new Intl.DateTimeFormat('en', {
    timeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(now);
  const today = (type: Intl.DateTimeFormatPartTypes) =>
    Number(parts.find((part) => part.type === type)?.value);
  const soon = new Date(Date.UTC(today('year'), today('month') - 1, today('day') + 1));
  const juneStarts = new Date(Date.UTC(year, 5, 1)).getUTCDay();
  const saturday = 1 + ((6 - juneStarts + 7) % 7);
  const offHoliday = `${year}-06-${String(saturday).padStart(2, '0')}`;
  const observedHoliday = `${year}-06-${String(saturday + 2).padStart(2, '0')}`;
  while (
    [`${year}-12-24`, workingYear, nextYear, offHoliday, observedHoliday].includes(
      soon.toISOString().slice(0, 10),
    )
  )
    soon.setUTCDate(soon.getUTCDate() + 1);
  const upcomingHoliday = soon.toISOString().slice(0, 10);
  const dayKind = (date: string) => {
    const weekday = new Date(`${date}T00:00:00Z`).getUTCDay();
    return weekday >= 1 && weekday <= 4 ? /Holiday$/ : /Holiday on a regular day off$/;
  };
  const janDay = new Date(Date.UTC(year, 0, 1)).getUTCDay();
  const firstFriday = `${year}-01-${String(1 + ((5 - janDay + 7) % 7)).padStart(2, '0')}`;

  await page.goto(organizationOrigin);
  await register(page, `handbook-calendar-${Date.now()}`);
  const slug = await createOrganization(page, 'Aster Studio');
  await page.getByRole('tab', { name: 'Working calendar', exact: true }).click();
  await page.getByLabel('Time zone', { exact: true }).fill(timeZone);
  await page.getByRole('checkbox', { name: 'Friday', exact: true }).click();
  for (const date of ['12-24', '12-25'].map((day) => `${year}-${day}`).concat(nextYear)) {
    await page.getByLabel('Holiday date', { exact: true }).fill(date);
    await page.getByRole('button', { name: 'Add holiday', exact: true }).click();
  }
  await page.getByLabel('Holiday date', { exact: true }).fill(upcomingHoliday);
  await page.getByLabel('Holiday name (optional)', { exact: true }).fill('Team anniversary');
  await page.getByRole('button', { name: 'Add holiday', exact: true }).click();
  await page.getByLabel('Holiday date', { exact: true }).fill(offHoliday);
  await page.getByLabel('Holiday name (optional)', { exact: true }).fill('Foundation Day');
  await page.getByRole('button', { name: 'Add holiday', exact: true }).click();
  await page
    .locator('li')
    .filter({ hasText: 'Foundation Day' })
    .getByRole('button', { name: /^Edit / })
    .click();
  await page.getByRole('button', { name: 'Use next working day', exact: true }).click();
  await page.getByRole('button', { name: 'Save calendar', exact: true }).click();
  await expect(page.getByText('Calendar saved.', { exact: true })).toBeVisible();

  const handbook = `${employeeOrigin}/organizations/${slug}/handbook/calendar`;
  const home = `${employeeOrigin}/organizations/${slug}/home`;
  await page.goto(employeeOrigin);
  await expectScreen(page, home, page.getByRole('heading', { name: 'Home', exact: true }));
  const pending = page.getByRole('region', { name: 'Pending work' });
  await expect(pending.getByText('You have no pending tasks.')).toBeVisible();
  await expect(pending.getByRole('link', { name: 'Open Inbox' })).toHaveAttribute(
    'href',
    `/organizations/${slug}/inbox`,
  );
  const upcoming = page.getByRole('region', { name: 'Upcoming holidays' });
  const anniversary = upcoming.getByRole('listitem').filter({ hasText: 'Team anniversary' });
  await expect(anniversary.locator('time')).toHaveAttribute('datetime', upcomingHoliday);
  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
  await upcoming.getByRole('link', { name: 'Working calendar' }).click();
  await page.setViewportSize({ width: 1440, height: 960 });
  const heading = page.getByRole('heading', { name: 'Working calendar', exact: true });
  await expectScreen(page, handbook, heading);
  const sectionLinks = page.getByRole('navigation', { name: 'Handbook pages', exact: true });
  const calendarLink = sectionLinks.getByRole('link', { name: 'Working calendar', exact: true });
  await expect(calendarLink).toHaveAttribute('aria-current', 'page');
  await expect(page.getByRole('table')).toHaveCount(12);
  await expect(page.getByRole('button', { name: String(year), exact: true })).toHaveAttribute(
    'aria-pressed',
    'true',
  );
  await expect(page.locator(`time[datetime="${workingYear}"]`)).toHaveAttribute(
    'title',
    dayKind(workingYear),
  );
  await expect(page.locator(`table time[datetime="${offHoliday}"]`)).toHaveAttribute(
    'title',
    /Foundation Day · Holiday on a regular day off$/,
  );
  await expect(page.locator(`table time[datetime="${observedHoliday}"]`)).toHaveAttribute(
    'title',
    /Foundation Day · Observed holiday$/,
  );
  await expect(page.locator(`time[datetime="${firstFriday}"]`)).toHaveAttribute(
    'title',
    /Regular day off$/,
  );
  const swatches = page
    .getByRole('list', { name: 'Calendar legend', exact: true })
    .locator('li > span[aria-hidden="true"]');
  async function expectDistinctDayColors() {
    const colors = await swatches.evaluateAll((items) =>
      items.map((item) => getComputedStyle(item).backgroundColor),
    );
    expect(new Set(colors).size).toBe(5);
  }
  await expectDistinctDayColors();
  await page.screenshot({ path: testInfo.outputPath('handbook-year-desktop.png'), fullPage: true });
  await page.emulateMedia({ colorScheme: 'dark' });
  await expect(page.locator('html')).toHaveClass(/\bdark\b/);
  await expectDistinctDayColors();
  await page.screenshot({
    path: testInfo.outputPath('handbook-year-dark.png'),
    fullPage: true,
    animations: 'disabled',
  });
  await page.emulateMedia({ colorScheme: 'light' });

  await page.getByRole('button', { name: String(year + 1), exact: true }).click();
  await expectScreen(page, `${handbook}?year=${year + 1}`, heading);
  await expect(page.locator(`time[datetime="${nextYear}"]`)).toHaveAttribute(
    'title',
    dayKind(nextYear),
  );
  await expect(page.locator(`time[datetime="${workingYear}"]`)).toHaveCount(0);
  await page.reload();
  await expect(page.getByRole('button', { name: String(year + 1), exact: true })).toHaveAttribute(
    'aria-pressed',
    'true',
  );
  await expect(page.getByRole('button', { name: 'Save calendar', exact: true })).toHaveCount(0);

  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
  await page.screenshot({ path: testInfo.outputPath('handbook-year-mobile.png') });
  await page.getByRole('button', { name: 'Handbook pages', exact: true }).click();
  await expect(calendarLink).toHaveAttribute('aria-current', 'page');
  await page.goto(`${employeeOrigin}/organizations/${slug}/handbook/pages`);
  await expectScreen(page, handbook, heading);
});
