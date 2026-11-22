import { employeeOrigin, organizationOrigin } from '../environment';
import { expect, test } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { expectScreen, openPopup } from '../readiness';

test('the Handbook shows the current and next working calendar saved by Organization', async ({
  page,
}, testInfo) => {
  const timeZone = 'Europe/Kyiv';
  const year = Number(
    new Intl.DateTimeFormat('en', { timeZone, year: 'numeric' }).format(new Date()),
  );
  const workingYear = `${year}-12-25`;
  const nextYear = `${year + 1}-01-01`;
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
  await page.getByRole('button', { name: 'Save calendar', exact: true }).click();
  await expect(page.getByText('Calendar saved.', { exact: true })).toBeVisible();

  const handbook = `${employeeOrigin}/organizations/${slug}/handbook/calendar`;
  await page.goto(`${employeeOrigin}/organizations/${slug}/inbox`);
  await openPopup(
    page.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
    page.getByRole('dialog'),
  );
  await page.getByRole('link', { name: 'Handbook', exact: true }).click();
  await page.getByRole('link', { name: 'Working calendar', exact: true }).click();
  const heading = page.getByRole('heading', { name: 'Working calendar', exact: true });
  await expectScreen(page, handbook, heading);
  await expect(page.getByRole('table')).toHaveCount(12);
  await expect(page.getByRole('button', { name: String(year), exact: true })).toHaveAttribute(
    'aria-pressed',
    'true',
  );
  await expect(page.locator(`time[datetime="${workingYear}"]`)).toHaveAttribute(
    'title',
    /Holiday$/,
  );
  await expect(page.locator(`time[datetime="${firstFriday}"]`)).toHaveAttribute(
    'title',
    /Regular day off$/,
  );
  await page.screenshot({ path: testInfo.outputPath('handbook-year-desktop.png'), fullPage: true });

  await page.getByRole('button', { name: String(year + 1), exact: true }).click();
  await expectScreen(page, `${handbook}?year=${year + 1}`, heading);
  await expect(page.locator(`time[datetime="${nextYear}"]`)).toHaveAttribute('title', /Holiday$/);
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
  await page.getByRole('link', { name: 'Handbook', exact: true }).click();
  await expectScreen(
    page,
    `${employeeOrigin}/organizations/${slug}/handbook/pages`,
    page.getByRole('link', { name: 'Working calendar', exact: true }),
  );
});
