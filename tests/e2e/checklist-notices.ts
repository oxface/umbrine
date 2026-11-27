import { expect, type Page } from './fixtures';
import { expectScreen } from './readiness';

export async function openChecklistNotices(page: Page, notificationsUrl: string) {
  await page.goto(notificationsUrl);
  const list = page.getByRole('region', { name: 'Notification list', exact: true });
  await expectScreen(page, notificationsUrl, list);
  return list;
}

export async function openAssignedActivity(page: Page, activityUrl: string, title: string) {
  await expectScreen(page, activityUrl, page.getByRole('heading', { name: title, exact: true }));
  const confirm = page.getByRole('button', { name: 'Confirm external work complete', exact: true });
  await expect(confirm).toBeVisible();
  return confirm;
}
