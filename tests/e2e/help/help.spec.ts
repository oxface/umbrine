import { chooseOption, expectAddress, expectScreen, openPopup } from '../readiness';
import { newAppContext, expect, test } from '../fixtures';
import {
  helpOrigin,
  employeeOrigin,
  projectsOrigin,
  growthOrigin,
  hiringOrigin,
  organizationOrigin,
  personnelOrigin,
  operatorOrigin,
  servedPortals,
} from '../environment';
import { expectNoHorizontalOverflow } from '../layout';
import { register } from '../identity';
import { createOrganization } from '../organizations';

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
    const portalOrigins = {
      organization: organizationOrigin,
      personnel: personnelOrigin,
      hiring: hiringOrigin,
      growth: growthOrigin,
      operator: operatorOrigin,
      employee: employeeOrigin,
      projects: projectsOrigin,
    };
    for (const [name, origin] of Object.entries(portalOrigins)) {
      if (!servedPortals.has(name)) continue;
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
    await expect(
      page.getByRole('heading', { name: 'Prepare and complete employee probation', exact: true }),
    ).toBeFocused();
    await page.setViewportSize({ width: 390, height: 844 });
    const growthSection = page.getByRole('link', {
      name: 'Prepare the Growth review',
      exact: true,
    });
    await growthSection.focus();
    await page.keyboard.press('Enter');
    await expectAddress(page, helpOrigin + '/personnel/probation#help-growth-review');
    await expect(page.locator('#help-growth-review')).toBeInViewport();
    await expect(page.locator('#help-growth-review')).toBeFocused();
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

test('Handbook Help is findable by staff policy terminology', async ({ page, context }) => {
  const title = 'Publish Handbook pages and maintain the working calendar';
  const handbookLink = /^Publish Handbook pages and maintain the working calendar/;
  await page.goto(helpOrigin);
  await expectScreen(
    page,
    helpOrigin + '/',
    page.getByRole('heading', { name: 'Help', exact: true }),
  );

  const search = page.getByLabel('Search guides', { exact: true });
  const handbook = page.getByRole('link', { name: handbookLink });
  const unrelated = page.getByRole('link', { name: /^Close a reporting month/ });
  await expect(unrelated).toBeVisible();
  for (const term of ['staff policy', 'handbook']) {
    await search.fill(term);
    await expect(handbook).toBeVisible();
    await expect(unrelated).toHaveCount(0);
  }

  await page.goto(organizationOrigin);
  const entry = page.getByRole('link', { name: 'Help (opens in a new tab)', exact: true });
  await expectScreen(page, organizationOrigin + '/', entry);
  const [help] = await Promise.all([context.waitForEvent('page'), entry.click()]);
  await expectScreen(
    help,
    helpOrigin + '/',
    help.getByRole('heading', { name: 'Help', exact: true }),
  );
  await help.getByLabel('Search guides', { exact: true }).fill('staff policy');
  await help.getByRole('link', { name: handbookLink }).click();
  await expectScreen(
    help,
    helpOrigin + '/organization/handbook-calendar',
    help.getByRole('heading', { name: title, exact: true }),
  );
});

test('CSV import Help explains where to resume a partial import', async ({ page }) => {
  await page.goto(helpOrigin);
  await expectScreen(
    page,
    helpOrigin + '/',
    page.getByRole('heading', { name: 'Help', exact: true }),
  );

  const search = page.getByLabel('Search guides', { exact: true });
  const guide = page.getByRole('link', { name: /^People and account links/ });
  for (const term of [
    'CSV import',
    'resume import',
    'people import',
    'bulk employment import',
    'import employment start dates',
  ]) {
    await search.fill(term);
    await expect(guide).toBeVisible();
  }

  await guide.click();
  await expectScreen(
    page,
    helpOrigin + '/personnel/people',
    page.getByRole('heading', { name: 'People and account links', exact: true }),
  );
  await page.getByRole('link', { name: 'Resume import batches', exact: true }).click();
  await expectAddress(page, helpOrigin + '/personnel/people#help-resume-import');
  await expect(page.getByText(/first unconfirmed batch/)).toBeVisible();
});

test('verified employment import opens the specific public recovery guide', async ({
  page,
  context,
}) => {
  await page.goto(organizationOrigin);
  await register(page, `employment-help-${Date.now()}`);
  const slug = await createOrganization(page, 'Employment Help Studio');
  const workspace = `/organizations/${slug}`;
  const session = await (await page.request.get('/api/session')).json();
  const grant = await page.request.put(`/api${workspace}/business-grants/${session.user.id}`, {
    headers: { 'X-CSRF-TOKEN': session.csrfToken },
    data: { permission: 'personnel.people.manage', isGranted: true, expectedVersion: 0 },
  });
  await expect(grant).toBeOK();

  const peopleUrl = personnelOrigin + workspace + '/people';
  await page.goto(peopleUrl);
  const importMenu = page.getByRole('button', { name: 'Import CSV', exact: true });
  const menu = page.getByRole('menu');
  const title = 'Import verified employment from CSV';
  await expectScreen(page, peopleUrl, importMenu);
  await openPopup(importMenu, menu);
  await menu.getByRole('menuitem', { name: title, exact: true }).click();
  const panel = page.getByRole('dialog', { name: title, exact: true });
  const link = panel.getByRole('link', {
    name: `Help with ${title} (opens in a new tab)`,
    exact: true,
  });
  const [guide] = await Promise.all([context.waitForEvent('page'), link.click()]);
  const heading = guide.getByRole('heading', { name: 'Import verified employment', exact: true });
  await expectScreen(guide, helpOrigin + '/personnel/people#help-employment-import', heading);
  await expect(heading).toBeInViewport();
  const correction = guide.getByRole('link', {
    name: 'propose a verified employment correction',
    exact: true,
  });
  await expect(correction).toHaveAttribute('href', '#help-correct-verified-employment');
});

test('Handbook authoring opens the contextual publishing guide', async ({ page, context }) => {
  await page.goto(organizationOrigin);
  await register(page, `handbook-help-${Date.now()}`);
  const name = 'Handbook Help Studio';
  const slug = await createOrganization(page, name);
  const workspace = `/organizations/${slug}`;
  const session = await (await page.request.get('/api/session')).json();
  const grant = await page.request.put(`/api${workspace}/business-grants/${session.user.id}`, {
    headers: { 'X-CSRF-TOKEN': session.csrfToken },
    data: { permission: 'handbook.pages.manage-drafts', isGranted: true, expectedVersion: 0 },
  });
  await expect(grant).toBeOK();

  await page.reload();
  await expectScreen(page, organizationOrigin + workspace, page.getByRole('heading', { name }));
  await openPopup(
    page.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
    page.getByRole('dialog'),
  );
  await page.getByRole('link', { name: 'Handbook authoring', exact: true }).click();
  const help = page.getByRole('link', {
    name: 'Help with Handbook authoring (opens in a new tab)',
    exact: true,
  });
  await expectScreen(page, `${organizationOrigin}${workspace}/handbook/pages`, help);
  const [guide] = await Promise.all([context.waitForEvent('page'), help.click()]);
  const publishing = guide.getByRole('heading', { name: 'Draft and publish a Handbook page' });
  await expectScreen(
    guide,
    `${helpOrigin}/organization/handbook-calendar#help-publishing`,
    publishing,
  );
  await expect(publishing).toBeInViewport();
  await guide.close();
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
  await expectScreen(
    page,
    helpOrigin + '/personnel/onboarding',
    page.getByRole('heading', { name: 'Onboard a confirmed hire', exact: true }),
  );
  await expect(page.getByText(/An active member can receive checklist work/)).toBeVisible();
  await page.getByRole('link', { name: 'Change the joining date', exact: true }).click();
  await expectAddress(page, helpOrigin + '/personnel/onboarding#help-joining-date');
  await expect(page.locator('#help-joining-date')).toBeInViewport();
  await expect(page.getByText(/existing activity deadlines stay in effect/)).toBeVisible();
});

test('customer searches find readmission, import corrections, work notes, and personal work', async ({
  page,
}) => {
  await page.goto(helpOrigin);
  const search = page.getByLabel('Search guides', { exact: true });
  const access = page.getByRole('link', { name: /^Invite people and configure access/ });
  for (const term of ['returning employee', 'reactivate account', 'reinstate', 'restore access']) {
    await search.fill(term);
    await expect(access).toBeVisible();
  }
  await access.click();
  await page.getByRole('link', { name: 'Readmit a returning employee', exact: true }).click();
  await expect(page.locator('#help-readmission')).toBeFocused();
  await page.getByRole('link', { name: 'reapprove project responsibilities', exact: true }).click();
  await expect(page.locator('#help-reviewer-readmission')).toBeFocused();
  await page.getByRole('link', { name: 'All guides', exact: true }).click();

  const people = page.getByRole('link', { name: /^People and account links/ });
  for (const term of [
    'employment CSV',
    'verified start date',
    'conflicting start date',
    'correct employment start date',
    'bulk import   employment start dates',
  ]) {
    await search.fill(term);
    await expect(people).toBeVisible();
  }
  await people.click();
  await page
    .getByRole('link', { name: 'propose a verified employment correction', exact: true })
    .click();
  await expect(page.locator('#help-correct-verified-employment')).toBeFocused();
  await page.getByRole('link', { name: 'All guides', exact: true }).click();

  const reviewer = page.getByRole('link', {
    name: /^Review time entries and monitor reporting coverage/,
  });
  for (const term of ['work note', 'time entry context', 'first submission']) {
    await search.fill(term);
    await expect(reviewer).toBeVisible();
  }
  await reviewer.click();
  await expect(page.getByText('Work note', { exact: true })).toBeVisible();
  await page.getByRole('link', { name: 'All guides', exact: true }).click();

  const personalWork = page.getByRole('link', {
    name: /^Find pending work and updates in Employee/,
  });
  for (const term of ['Employee Home', 'pending work', 'mark a notification read']) {
    await search.fill(term);
    await expect(personalWork).toBeVisible();
  }
});
