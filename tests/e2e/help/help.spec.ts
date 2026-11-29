import { chooseOption, expectAddress, expectScreen } from '../readiness';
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
    const search = page.getByLabel('Search guides', { exact: true });
    await search.fill('probation');
    await page.getByRole('link', { name: /^Prepare and complete employee probation/ }).click();
    await expectScreen(
      page,
      helpOrigin + '/personnel/probation',
      page.getByRole('heading', { name: 'Prepare and complete employee probation', exact: true }),
    );
    await page.getByRole('link', { name: 'Prepare the Growth review', exact: true }).click();
    await expectAddress(page, helpOrigin + '/personnel/probation#help-growth-review');
    await expect(page.locator('#help-growth-review')).toBeInViewport();
    await page.getByRole('link', { name: 'All guides', exact: true }).click();

    await search.fill('planning window');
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

test('reporting guides are grouped and link to the related Leave workflow', async ({ page }) => {
  await page.goto(helpOrigin);
  await expectScreen(
    page,
    helpOrigin + '/',
    page.getByRole('heading', { name: 'Help', exact: true }),
  );
  const topic = page.getByRole('combobox', { name: 'Topic', exact: true });
  await topic.fill('Time reporting');
  await chooseOption(topic, page.getByRole('option', { name: 'Time reporting', exact: true }));
  await expect(page.getByRole('link', { name: /^Record and submit your time/ })).toBeVisible();
  await expect(
    page.getByRole('link', { name: /^Review time entries and monitor reporting coverage/ }),
  ).toBeVisible();
  await expect(page.getByRole('link', { name: /^Request leave, arrange coverage/ })).toHaveCount(0);

  const closureTitle = 'Close a reporting month and handle later corrections';
  await page.getByRole('link', { name: /^Close a reporting month/ }).click();
  await expectScreen(
    page,
    helpOrigin + '/time-reporting/closure',
    page.getByRole('heading', { name: closureTitle, exact: true }),
  );
  await page
    .getByRole('link', { name: 'Reconcile a later leave or sickness change', exact: true })
    .click();
  await expectAddress(page, helpOrigin + '/time-reporting/closure#help-absence');
  await expect(page.locator('#help-absence')).toBeInViewport();

  await page.getByRole('link', { name: 'Employee Leave', exact: true }).click();
  await expectScreen(
    page,
    helpOrigin + '/employee/leave',
    page.getByRole('heading', {
      name: 'Request leave, arrange coverage and report sickness',
      exact: true,
    }),
  );
  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
});

test('Hiring progression searches lead to the bounded Personnel handoff', async ({ page }) => {
  await page.goto(helpOrigin);
  const search = page.getByLabel('Search guides', { exact: true });
  const hiring = page.getByRole('link', { name: /^Hiring stage progression and confirmed hire/ });
  for (const term of ['stage progression', 'offer', 'confirmed hire']) {
    await search.fill(term);
    await expect(hiring).toBeVisible();
  }

  await hiring.click();
  await expectScreen(
    page,
    helpOrigin + '/hiring/progression',
    page.getByRole('heading', { name: 'Hiring stage progression and confirmed hire', exact: true }),
  );
  await page.getByRole('link', { name: 'Apply the confirmed-hire handoff', exact: true }).click();
  await expectAddress(page, helpOrigin + '/hiring/progression#help-personnel');
  await expect(page.locator('#help-personnel')).toBeInViewport();
  await page.getByRole('link', { name: 'Onboard a confirmed hire', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: 'Onboard a confirmed hire', exact: true }),
  ).toBeVisible();
});
