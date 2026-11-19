import { expectAddress, expectScreen } from '../readiness';
import { newAppContext, expect, test } from '../fixtures';
import {
  helpOrigin,
  growthOrigin,
  hiringOrigin,
  organizationOrigin,
  personnelOrigin,
  operatorOrigin,
} from '../environment';
import { expectNoHorizontalOverflow } from '../layout';

test('global Help is public, searchable and reachable from every portal @smoke', async ({
  browser,
}) => {
  const context = await newAppContext(browser, {
    ignoreHTTPSErrors: true,
    viewport: { width: 1440, height: 1000 },
  });
  try {
    const page = await context.newPage();
    const helpRequests: string[] = [];
    page.on('request', (request) => helpRequests.push(new URL(request.url()).pathname));
    await page.goto(helpOrigin);
    await expectScreen(
      page,
      `${helpOrigin}/`,
      page.getByRole('heading', { name: 'Help', exact: true }),
    );
    for (const origin of [
      organizationOrigin,
      personnelOrigin,
      hiringOrigin,
      growthOrigin,
      operatorOrigin,
    ]) {
      const portal = await context.newPage();
      await portal.goto(origin);
      const link = portal.getByRole('link', { name: 'Help (opens in a new tab)', exact: true });
      await expect(link).toHaveAttribute('href', helpOrigin + '/');
      await expect(link).toHaveAttribute('target', '_blank');
      const [guide] = await Promise.all([context.waitForEvent('page'), link.click()]);
      await expect(guide.getByRole('heading', { name: 'Help', exact: true })).toBeVisible();
      await guide.close();
      await portal.close();
    }
    await page.getByLabel('Search guides', { exact: true }).fill('planning window');
    await page.getByRole('link', { name: /^Your development roadmap/ }).click();
    await page.getByRole('link', { name: 'Choose a planning window', exact: true }).click();
    await expectAddress(page, helpOrigin + '/growth/planning#help-dates');
    await expect(page.locator('#help-dates')).toBeInViewport();
    await page.reload();
    await expect(page.locator('#help-dates')).toBeInViewport();
    await page
      .getByRole('link', { name: 'Choose a planning window', exact: true })
      .scrollIntoViewIfNeeded();
    await page.getByRole('link', { name: 'Choose a planning window', exact: true }).click();
    await expect(page.locator('#help-dates')).toBeInViewport();
    await page.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(page);
    await page.getByRole('link', { name: 'All guides', exact: true }).click();
    await page.getByRole('combobox', { name: 'Topic', exact: true }).fill('Hiring');
    await page.getByRole('option', { name: 'Hiring', exact: true }).click();
    await expect(page.getByRole('link', { name: /^Prepare an interview/ })).toBeVisible();
    await expect(page.getByRole('link', { name: /^Your development roadmap/ })).toHaveCount(0);
    await expectNoHorizontalOverflow(page);
    await page.goto(helpOrigin + '/growth/missing-guide');
    await expect(page.getByRole('status')).toContainText('This guide could not be found');
    await expect(page.getByLabel('Search guides', { exact: true })).toBeVisible();
    await page.goto(helpOrigin + '/growth/planning#missing-section');
    await expect(page.getByRole('status')).toContainText('This section could not be found');
    expect(helpRequests.some((path) => path.startsWith('/api/') || path.startsWith('/auth/'))).toBe(
      false,
    );
  } finally {
    await context.close();
  }
});
