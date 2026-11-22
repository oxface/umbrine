import { expect, test } from '../fixtures';
import { register } from '../identity';
import { createOrganization } from '../organizations';

test('an administrator saves the working calendar and recovers from a stale edit', async ({
  page,
}, testInfo) => {
  await page.goto('/');
  await register(page, `calendar-${Date.now()}`);
  await createOrganization(page, 'Aster Studio');

  const calendarTab = page.getByRole('tab', { name: 'Working calendar', exact: true });
  const timeZone = page.getByLabel('Time zone', { exact: true });
  const friday = page.getByRole('checkbox', { name: 'Friday', exact: true });
  const saveCalendar = page.getByRole('button', { name: 'Save calendar', exact: true });
  await calendarTab.click();
  await expect(timeZone).toHaveValue('UTC');
  await expect(friday).toBeChecked();
  await expect(page.getByText('No holidays added.')).toBeVisible();

  await timeZone.fill('Europe/Kyiv');
  await page.getByRole('tab', { name: 'General', exact: true }).click();
  await page.getByLabel('Organization name', { exact: true }).fill('Aster Studio · Operations');
  await page.getByRole('button', { name: 'Save changes', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Aster Studio · Operations' })).toBeVisible();
  await calendarTab.click();
  await saveCalendar.click();
  await expect(page.getByRole('alert')).toContainText('The organization changed');
  await expect(timeZone).toHaveValue('Europe/Kyiv');
  await page.getByRole('button', { name: 'Discard edits and reload' }).click();
  await expect(timeZone).toHaveValue('UTC');
  await expect(saveCalendar).toBeDisabled();

  await timeZone.fill('Europe/Kyiv');
  await friday.click();
  await expect(friday).not.toBeChecked();
  const holidayDate = page.getByLabel('Holiday date', { exact: true });
  const addHoliday = page.getByRole('button', { name: 'Add holiday', exact: true });
  for (const date of ['2026-12-25', '2027-01-01', '2027-01-07']) {
    await holidayDate.fill(date);
    await addHoliday.click();
  }
  await page.getByRole('button', { name: 'Remove January 7, 2027', exact: true }).click();
  await saveCalendar.click();
  await expect(page.getByText('Calendar saved.', { exact: true })).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('working-calendar-desktop.png'),
    fullPage: true,
  });

  await page.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(page.getByText('Working calendar updated', { exact: true })).toBeVisible();
  await page.reload();
  await calendarTab.click();
  await expect(timeZone).toHaveValue('Europe/Kyiv');
  await expect(friday).not.toBeChecked();
  await expect(page.getByText('December 25, 2026', { exact: true })).toBeVisible();
  await expect(page.getByText('January 1, 2027', { exact: true })).toBeVisible();
  await expect(page.getByText('January 7, 2027', { exact: true })).toHaveCount(0);

  await page.setViewportSize({ width: 390, height: 844 });
  await expect(saveCalendar).toBeVisible();
  await expect
    .poll(() =>
      page.evaluate(() => {
        const { scrollWidth, clientWidth } = document.documentElement;
        return scrollWidth - clientWidth;
      }),
    )
    .toBe(0);
  await page.screenshot({
    path: testInfo.outputPath('working-calendar-mobile.png'),
    fullPage: true,
  });
});
