import type { components } from '../../../packages/api-client/src/generated/api';
import { projectsOrigin } from '../environment';
import { expect, newAppContext, test, type Browser, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectScreen, openPopup } from '../readiness';

type Schema = components['schemas'];

async function linkPerson(
  page: Page,
  organizationApi: string,
  headers: Record<string, string>,
  displayName: string,
  userId: string,
) {
  const created = await page.request.post(`${organizationApi}/personnel/people`, {
    headers,
    data: { displayName, contactEmail: null },
  });
  await expect(created).toBeOK();
  const person = (await created.json()) as Schema['PersonDetail'];
  const personPath = `${organizationApi}/personnel/people/${person.slug}`;
  const appliedResponse = await page.request.post(`${personPath}/apply`, {
    headers,
    data: { expectedVersion: person.version },
  });
  await expect(appliedResponse).toBeOK();
  const applied = (await appliedResponse.json()) as Schema['PersonDetail'];
  await expect(
    await page.request.put(`${personPath}/account`, {
      headers,
      data: { userId, expectedVersion: applied.version },
    }),
  ).toBeOK();
  return person;
}

async function inviteSubstitute(owner: Page, browser: Browser) {
  const username = `projects-substitute-${Date.now()}`;
  const email = `${username}@example.test`;
  await owner.getByRole('tab', { name: 'Membership', exact: true }).click();
  await owner.getByLabel('Recipient email').fill(email);
  await owner.getByRole('button', { name: 'Send invitation', exact: true }).click();
  const invitation = owner.getByLabel('Invitation link', { exact: true });
  await expect(invitation).toBeVisible();

  const context = await newAppContext(browser);
  try {
    const invitee = await context.newPage();
    await invitee.goto(await invitation.inputValue());
    await register(invitee, username, email);
    await invitee.getByRole('button', { name: 'Accept invitation', exact: true }).click();
    await expect(
      invitee.getByRole('link', { name: 'Open organization', exact: true }),
    ).toBeVisible();
    const sessionResponse = await invitee.request.get('/api/session');
    await expect(sessionResponse).toBeOK();
    return ((await sessionResponse.json()) as Schema['SessionResponse']).user.id;
  } finally {
    await context.close();
  }
}

test('a coordinator configures reporting and manages dated participation in Projects', async ({
  page,
  browser,
}, testInfo) => {
  // This journey provisions two real accounts before exercising catalogue, reporting and participation.
  test.slow();
  await page.goto('/');
  await register(page, `projects-coordinator-${Date.now()}`);
  const slug = await createOrganization(page, 'Aster Studio');
  const api = `/api/organizations/${slug}`;
  const projectsPath = `${api}/projects`;
  const session = (await (
    await page.request.get('/api/session')
  ).json()) as Schema['SessionResponse'];
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };

  expect((await page.request.get(`${projectsPath}/catalogue`)).status()).toBe(403);
  for (const permission of [
    'projects.catalogue.manage',
    'projects.assignments.manage',
    'personnel.people.manage',
    'personnel.people.link-accounts',
  ]) {
    await expect(
      await page.request.put(`${api}/business-grants/${session.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }

  const person = await linkPerson(page, api, headers, 'Riley Chen', session.user.id);
  const substituteId = await inviteSubstitute(page, browser);
  await linkPerson(page, api, headers, 'Casey Vale', substituteId);

  await openPopup(
    page.getByRole('button', { name: 'Apps', exact: true, includeHidden: true }),
    page.getByRole('menu'),
  );
  await page.getByRole('menuitem', { name: /^Projects\b/ }).click();
  const navigation = page.getByRole('dialog', { name: 'Projects', exact: true });
  const openNavigation = () =>
    openPopup(
      page.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
      navigation,
    );
  const projectsLink = navigation.getByRole('link', { name: 'Projects', exact: true });
  const accountsLink = navigation.getByRole('link', { name: 'Customer accounts', exact: true });
  const catalogue = `${projectsOrigin}/organizations/${slug}/projects`;
  const catalogueHeading = page.getByRole('heading', { name: 'Projects', level: 1, exact: true });
  const accountsPage = `${projectsOrigin}/organizations/${slug}/customer-accounts`;
  const accountsHeading = page.getByRole('heading', {
    name: 'Customer accounts',
    level: 1,
    exact: true,
  });
  const accountsTable = page.getByRole('table', { name: 'Customer accounts', exact: true });

  await expectScreen(page, catalogue, catalogueHeading);
  await openNavigation();
  await accountsLink.click();
  await expectScreen(page, accountsPage, accountsHeading);
  await page.getByRole('button', { name: 'New customer account', exact: true }).click();
  const account = page.getByRole('dialog', { name: 'New customer account', exact: true });
  await account.getByLabel('Customer account name', { exact: true }).fill('Northstar');
  await account.getByRole('button', { name: 'Create customer account', exact: true }).click();
  await expect(account).toBeHidden();
  await expect(accountsTable.getByRole('cell', { name: 'Northstar', exact: true })).toBeVisible();

  await openNavigation();
  await expect(accountsLink).toHaveAttribute('aria-current', 'page');
  await projectsLink.click();
  await expectScreen(page, catalogue, catalogueHeading);
  await page.getByRole('button', { name: 'New project', exact: true }).click();
  const project = page.getByRole('dialog', { name: 'New project', exact: true });
  await project.getByLabel('Project name', { exact: true }).fill('Mentoring');
  await project.getByRole('button', { name: 'Create project', exact: true }).click();
  const projectUrl = new RegExp(`^${catalogue}/[0-9a-f-]{36}$`);
  await expectScreen(
    page,
    projectUrl,
    page.getByRole('heading', { name: 'Mentoring', exact: true }),
  );
  await expect(page.getByText('Internal project', { exact: true })).toBeVisible();

  await page.goto(catalogue);
  await expectScreen(page, catalogue, catalogueHeading);
  await page.getByRole('button', { name: 'New project', exact: true }).click();
  await project.getByLabel('Project name', { exact: true }).fill('Atlas');
  const customer = project.getByRole('combobox', { name: 'Customer account', exact: true });
  await customer.click();
  await chooseOption(customer, page.getByRole('option', { name: 'Northstar', exact: true }));
  await project.getByRole('button', { name: 'Create project', exact: true }).click();
  const atlas = page.getByRole('heading', { name: 'Atlas', exact: true });
  await expectScreen(page, projectUrl, atlas);
  const atlasUrl = page.url();
  await openNavigation();
  await expect(projectsLink).toHaveAttribute('aria-current', 'page');
  await expect(accountsLink).not.toHaveAttribute('aria-current', 'page');
  await navigation.press('Escape');
  await expect(navigation).toBeHidden();
  const general = page.getByRole('tabpanel', { name: 'General', exact: true });
  await expect(general.getByRole('link', { name: 'Northstar', exact: true })).toBeVisible();
  await expect(general.getByRole('heading', { name: 'Time-report reviewers' })).toHaveCount(0);
  await page.screenshot({ path: testInfo.outputPath('project-general.png'), fullPage: true });

  const reportingTab = page.getByRole('tab', { name: 'Time reporting', exact: true });
  const reporting = page.getByRole('tabpanel', { name: 'Time reporting', exact: true });
  const articles = reporting.getByRole('table', { name: 'Reporting articles', exact: true });
  await reportingTab.click();
  const reportingUrl = `${atlasUrl}?tab=time-reporting`;
  await expectScreen(page, reportingUrl, reporting);
  await expect(reporting.getByText('No primary reviewer', { exact: true })).toBeVisible();
  await expect(reporting.getByText('No substitute reviewer', { exact: true })).toBeVisible();
  await reporting.getByRole('button', { name: 'Change reviewers', exact: true }).click();
  const configureReviewer = page.getByRole('dialog', { name: 'Change reviewers', exact: true });
  const reviewer = configureReviewer.getByRole('combobox', {
    name: 'Primary reviewer',
    exact: true,
  });
  const substitute = configureReviewer.getByRole('combobox', {
    name: 'Substitute reviewer',
    exact: true,
  });
  await expect(substitute).toBeDisabled();
  await reviewer.click();
  await chooseOption(reviewer, page.getByRole('option', { name: 'Riley Chen', exact: true }));
  await substitute.click();
  await expect(page.getByRole('option', { name: 'Riley Chen', exact: true })).toHaveCount(0);
  await chooseOption(substitute, page.getByRole('option', { name: 'Casey Vale', exact: true }));
  await page.screenshot({ path: testInfo.outputPath('project-reviewer-editor.png') });
  await configureReviewer.getByRole('button', { name: 'Save reviewers', exact: true }).click();
  await expect(configureReviewer).toBeHidden();
  await expect(reporting.getByText('Riley Chen', { exact: true })).toBeVisible();
  await expect(reporting.getByText('Casey Vale', { exact: true })).toBeVisible();
  await expect(
    reporting.getByText('No reporting articles configured.', { exact: true }),
  ).toBeVisible();
  const addArticle = page.getByRole('dialog', { name: 'Add reporting article', exact: true });
  for (const article of ['Development', 'Testing']) {
    await reporting.getByRole('button', { name: 'Add reporting article', exact: true }).click();
    await addArticle.getByLabel('Article name', { exact: true }).fill(article);
    await addArticle.getByRole('button', { name: 'Save reporting article', exact: true }).click();
    await expect(addArticle).toBeHidden();
    await expect(articles.getByRole('cell', { name: article, exact: true })).toBeVisible();
  }
  await articles.getByRole('button', { name: 'Rename Testing', exact: true }).click();
  const renameArticle = page.getByRole('dialog', { name: 'Rename reporting article', exact: true });
  await renameArticle.getByLabel('Article name', { exact: true }).fill('Quality assurance');
  await page.screenshot({ path: testInfo.outputPath('project-rename-reporting-article.png') });
  await renameArticle.getByRole('button', { name: 'Save reporting article', exact: true }).click();
  await expect(renameArticle).toBeHidden();
  await expect(
    articles.getByRole('cell', { name: 'Quality assurance', exact: true }),
  ).toBeVisible();
  await page.reload();
  await expectScreen(page, reportingUrl, reporting);
  await expect(reportingTab).toHaveAttribute('aria-selected', 'true');
  await expect(reporting.getByText('Riley Chen', { exact: true })).toBeVisible();
  await expect(reporting.getByText('Casey Vale', { exact: true })).toBeVisible();
  await expect(
    articles.getByRole('cell', { name: 'Quality assurance', exact: true }),
  ).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('project-time-reporting.png'),
    fullPage: true,
  });

  const assignmentTab = page.getByRole('tab', { name: 'Assignments', exact: true });
  await assignmentTab.click();
  const assignmentsUrl = `${atlasUrl}?tab=assignments`;
  const assignments = page.getByRole('tabpanel', { name: 'Assignments', exact: true });
  const assignmentsTable = assignments.getByRole('table', { name: 'Assignments', exact: true });
  await expectScreen(page, assignmentsUrl, assignments);
  await expect(reporting).toBeHidden();
  await page.getByRole('button', { name: 'New assignment', exact: true }).click();
  const assignment = page.getByRole('dialog', { name: 'New assignment', exact: true });
  const assignee = assignment.getByRole('combobox', { name: 'Person', exact: true });
  await assignee.click();
  await chooseOption(assignee, page.getByRole('option', { name: 'Riley Chen', exact: true }));
  await assignment.getByLabel('Project responsibility', { exact: true }).fill('Delivery lead');
  await assignment.getByLabel('Start date', { exact: true }).fill('2026-11-23');
  await page.screenshot({
    path: testInfo.outputPath('project-new-assignment-form.png'),
    animations: 'disabled',
  });
  await assignment.getByRole('button', { name: 'Add assignment', exact: true }).click();
  await expect(assignment).toBeHidden();
  await expect(
    assignmentsTable.getByRole('cell', { name: 'Delivery lead', exact: true }),
  ).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('projects-open-assignment.png'),
    fullPage: true,
  });

  const before = await page.request.get(`${projectsPath}/mine?workDate=2026-11-22`);
  await expect(before).toBeOK();
  expect(await before.json()).toEqual([]);
  const onStart = await page.request.get(`${projectsPath}/mine?workDate=2026-11-23`);
  await expect(onStart).toBeOK();
  expect((await onStart.json()) as Schema['Project'][]).toEqual([
    expect.objectContaining({
      name: 'Atlas',
      articles: [
        expect.objectContaining({ name: 'Development' }),
        expect.objectContaining({ name: 'Quality assurance' }),
      ],
    }),
  ]);

  const assignmentActions = assignmentsTable.getByRole('button', {
    name: 'More actions for Riley Chen',
    exact: true,
  });
  await assignmentActions.click();
  await page.getByRole('menuitem', { name: 'End assignment for Riley Chen', exact: true }).click();
  const end = page.getByRole('dialog', { name: 'End assignment', exact: true });
  await end.getByLabel('End date', { exact: true }).fill('2026-11-27');
  await end.getByRole('button', { name: 'End assignment', exact: true }).click();
  await expect(end).toBeHidden();
  await expect(assignmentActions).toHaveCount(0);
  await page.reload();
  await expectScreen(page, assignmentsUrl, atlas);
  await expect(assignmentTab).toHaveAttribute('aria-selected', 'true');
  await expect(
    assignmentsTable.getByRole('cell', { name: 'Delivery lead', exact: true }),
  ).toBeVisible();
  await expect(assignmentActions).toHaveCount(0);
  await expect(assignmentsTable.locator('time[datetime="2026-11-27"]')).toBeVisible();
  const after = await page.request.get(`${projectsPath}/mine?workDate=2026-11-28`);
  await expect(after).toBeOK();
  expect(await after.json()).toEqual([]);

  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
  const assignmentCard = assignments.getByRole('article', { name: 'Riley Chen', exact: true });
  await expect(assignmentCard.locator('time[datetime="2026-11-27"]')).toBeVisible();
  const sections = page.getByRole('tablist', { name: 'Project sections', exact: true });
  await expect.poll(() => sections.evaluate((tabs) => tabs.scrollWidth - tabs.clientWidth)).toBe(0);
  await page.screenshot({
    path: testInfo.outputPath('projects-ended-assignment-mobile.png'),
    fullPage: true,
  });

  const duplicateResponse = await page.request.post(`${api}/personnel/people`, {
    headers,
    data: { displayName: 'Riley Chen', contactEmail: null },
  });
  await expect(duplicateResponse).toBeOK();
  const duplicate = (await duplicateResponse.json()) as Schema['PersonDetail'];
  await expect(
    await page.request.post(`${api}/personnel/people/${duplicate.slug}/apply`, {
      headers,
      data: { expectedVersion: duplicate.version },
    }),
  ).toBeOK();
  await page.reload();
  await expectScreen(page, assignmentsUrl, atlas);
  await expect(assignmentTab).toHaveAttribute('aria-selected', 'true');
  await page.getByRole('button', { name: 'New assignment', exact: true }).click();
  await assignee.click();
  for (const address of [person.slug, duplicate.slug]) {
    await expect(
      page.getByRole('option', { name: `Riley Chen (${address})`, exact: true }),
    ).toBeVisible();
  }

  await page.setViewportSize({ width: 1440, height: 960 });
  await page.goto(catalogue);
  await expectScreen(page, catalogue, catalogueHeading);
  const projectsTable = page.getByRole('table', { name: 'Projects', exact: true });
  const atlasRow = projectsTable.getByRole('row').filter({ hasText: 'Atlas' });
  await expect(atlasRow.getByRole('link', { name: 'Atlas', exact: true })).toBeVisible();
  await expect(atlasRow.getByRole('cell', { name: 'Northstar', exact: true })).toBeVisible();
  const mentoringRow = projectsTable.getByRole('row').filter({ hasText: 'Mentoring' });
  await expect(
    mentoringRow.getByRole('cell', { name: 'Internal project', exact: true }),
  ).toBeVisible();
  const searchProjects = page.getByRole('searchbox', {
    name: 'Search projects by name',
    exact: true,
  });
  await searchProjects.fill('atlas');
  await expect(mentoringRow).toHaveCount(0);
  await expect(atlasRow).toBeVisible();
  await searchProjects.clear();
  await expect(mentoringRow).toBeVisible();
  await expectNoHorizontalOverflow(page);
  await page.screenshot({ path: testInfo.outputPath('projects-catalogue.png'), fullPage: true });

  await atlasRow.getByRole('link', { name: 'Atlas', exact: true }).click();
  await expectScreen(page, atlasUrl, atlas);
  await page.getByRole('button', { name: 'Rename project', exact: true }).click();
  const rename = page.getByRole('dialog', { name: 'Rename project', exact: true });
  await rename.getByLabel('Project name', { exact: true }).fill('Atlas Delivery');
  await page.screenshot({ path: testInfo.outputPath('project-rename.png') });
  await rename.getByRole('button', { name: 'Save project name', exact: true }).click();
  const renamedProject = page.getByRole('heading', { name: 'Atlas Delivery', exact: true });
  await expect(rename).toBeHidden();
  await expect(renamedProject).toBeVisible();
  await page.reload();
  await expectScreen(page, atlasUrl, renamedProject);

  await openNavigation();
  await accountsLink.click();
  await expectScreen(page, accountsPage, accountsTable);
  const northstarRow = accountsTable.getByRole('row').filter({ hasText: 'Northstar' });
  await expect(northstarRow.getByRole('cell', { name: '1', exact: true })).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('projects-customer-accounts.png'),
    fullPage: true,
  });

  await northstarRow.getByRole('link', { name: 'Northstar', exact: true }).click();
  const northstarHeading = page.getByRole('heading', { level: 1, name: 'Northstar', exact: true });
  await expectScreen(page, new RegExp(`^${accountsPage}/[0-9a-f-]{36}$`), northstarHeading);
  const northstarUrl = page.url();
  await expect(
    page.getByRole('tabpanel', { name: 'General', exact: true }).getByText('Customer account name'),
  ).toBeVisible();
  await openNavigation();
  await expect(accountsLink).toHaveAttribute('aria-current', 'page');
  await navigation.press('Escape');
  await expect(navigation).toBeHidden();
  await page.screenshot({
    path: testInfo.outputPath('customer-account-general.png'),
    fullPage: true,
  });

  const accountProjects = page.getByRole('tabpanel', { name: 'Projects', exact: true });
  await page.getByRole('tab', { name: 'Projects', exact: true }).click();
  await expectScreen(page, `${northstarUrl}?tab=projects`, accountProjects);
  const linkedProject = accountProjects.getByRole('link', { name: 'Atlas Delivery', exact: true });
  await expect(linkedProject).toBeVisible();
  await expect(accountProjects.getByRole('link', { name: 'Mentoring', exact: true })).toHaveCount(
    0,
  );
  await page.reload();
  await expectScreen(page, `${northstarUrl}?tab=projects`, accountProjects);
  await expect(linkedProject).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('customer-account-projects.png'),
    fullPage: true,
  });

  await linkedProject.click();
  await expectScreen(page, atlasUrl, renamedProject);
  await general.getByRole('link', { name: 'Northstar', exact: true }).click();
  await expectScreen(page, northstarUrl, northstarHeading);
});

test('a coordinator reuses a team on two projects and maintains its roster independently', async ({
  page,
}, testInfo) => {
  test.slow();
  await page.goto('/');
  await register(page, `projects-teams-${Date.now()}`);
  const slug = await createOrganization(page, 'Aster Teams');
  const api = `/api/organizations/${slug}`;
  const session = (await (
    await page.request.get('/api/session')
  ).json()) as Schema['SessionResponse'];
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  for (const permission of [
    'projects.catalogue.manage',
    'projects.assignments.manage',
    'personnel.people.manage',
    'personnel.people.link-accounts',
  ]) {
    await expect(
      await page.request.put(`${api}/business-grants/${session.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }

  await linkPerson(page, api, headers, 'Riley Chen', session.user.id);
  const projects: Schema['Project'][] = [];
  for (const name of ['Atlas', 'Boreal']) {
    const response = await page.request.post(`${api}/projects`, {
      headers,
      data: { name, customerAccountId: null },
    });
    await expect(response).toBeOK();
    projects.push((await response.json()) as Schema['Project']);
  }

  const workspace = `${projectsOrigin}/organizations/${slug}`;
  await page.goto(`${workspace}/projects`);
  await expectScreen(
    page,
    `${workspace}/projects`,
    page.getByRole('heading', { name: 'Projects', level: 1 }),
  );
  const navigation = page.getByRole('dialog', { name: 'Projects', exact: true });
  await openPopup(
    page.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
    navigation,
  );
  await navigation.getByRole('link', { name: 'Teams', exact: true }).click();
  await expectScreen(
    page,
    `${workspace}/teams`,
    page.getByRole('heading', { name: 'Teams', level: 1 }),
  );

  await page.getByRole('button', { name: 'New team', exact: true }).click();
  const create = page.getByRole('dialog', { name: 'New team', exact: true });
  await create.getByLabel('Team name', { exact: true }).fill('Platform');
  await create.getByRole('button', { name: 'Create team', exact: true }).click();
  const detail = new RegExp(`^${workspace}/teams/[a-f0-9-]{36}$`);
  await expectScreen(page, detail, page.getByRole('heading', { name: 'Platform', exact: true }));
  const teamUrl = page.url();

  await page.getByRole('button', { name: 'Rename team', exact: true }).click();
  const rename = page.getByRole('dialog', { name: 'Rename team', exact: true });
  await rename.getByLabel('Team name', { exact: true }).fill('Platform Engineering');
  await rename.getByRole('button', { name: 'Save team name', exact: true }).click();
  await expect(rename).toBeHidden();
  await expect(
    page.getByRole('heading', { name: 'Platform Engineering', exact: true }),
  ).toBeVisible();

  await page.getByRole('button', { name: 'Add team member', exact: true }).click();
  const add = page.getByRole('dialog', { name: 'Add team member', exact: true });
  const person = add.getByRole('combobox', { name: 'Person', exact: true });
  await person.click();
  await chooseOption(person, page.getByRole('option', { name: 'Riley Chen', exact: true }));
  await add.getByRole('button', { name: 'Add member', exact: true }).click();
  await expect(add).toBeHidden();
  const roster = page.getByRole('table', { name: 'Members', exact: true });
  await expect(roster.getByRole('cell', { name: 'Riley Chen', exact: true })).toBeVisible();
  await page.screenshot({ path: testInfo.outputPath('team-members.png'), fullPage: true });

  for (const project of projects) {
    const path = `${workspace}/projects/${project.id}?tab=teams`;
    await page.goto(path);
    const linked = page.getByRole('tabpanel', { name: 'Teams', exact: true });
    await expectScreen(page, path, linked);
    await linked.getByRole('button', { name: 'Link team', exact: true }).click();
    const editor = page.getByRole('dialog', { name: 'Link team', exact: true });
    const team = editor.getByRole('combobox', { name: 'Team name', exact: true });
    await team.click();
    await chooseOption(
      team,
      page.getByRole('option', { name: 'Platform Engineering', exact: true }),
    );
    await editor.getByRole('button', { name: 'Link to project', exact: true }).click();
    await expect(editor).toBeHidden();
    await expect(
      linked.getByRole('link', { name: 'Platform Engineering', exact: true }),
    ).toBeVisible();

    const assignments = await page.request.get(`${api}/projects/${project.id}/assignments`);
    await expect(assignments).toBeOK();
    expect(await assignments.json()).toEqual([]);
    if (project.name === 'Atlas') {
      await page.screenshot({
        path: testInfo.outputPath('project-linked-team.png'),
        fullPage: true,
      });
    }
  }

  await page.getByRole('link', { name: 'Platform Engineering', exact: true }).click();
  await expectScreen(page, teamUrl, roster);
  await page.getByRole('tab', { name: 'Linked projects', exact: true }).click();
  const linkedProjects = page.getByRole('table', { name: 'Linked projects', exact: true });
  await expectScreen(page, `${teamUrl}?tab=projects`, linkedProjects);
  for (const { name } of projects) {
    await expect(linkedProjects.getByRole('link', { name, exact: true })).toBeVisible();
  }
  await page.screenshot({ path: testInfo.outputPath('team-linked-projects.png'), fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
  await page.screenshot({
    path: testInfo.outputPath('team-linked-projects-mobile.png'),
    fullPage: true,
  });
  await page.setViewportSize({ width: 1280, height: 720 });

  const atlas = `${workspace}/projects/${projects[0]!.id}?tab=teams`;
  await linkedProjects.getByRole('link', { name: 'Atlas', exact: true }).click();
  const actions = page.getByRole('button', {
    name: 'More actions for Platform Engineering',
    exact: true,
  });
  await expectScreen(page, atlas, actions);
  await openPopup(actions, page.getByRole('menu'));
  await page.getByRole('menuitem', { name: 'Unlink Platform Engineering', exact: true }).click();
  await expect(
    page.getByText('No teams are linked to this project.', { exact: true }),
  ).toBeVisible();

  await page.goto(teamUrl);
  const memberActions = roster.getByRole('button', {
    name: 'More actions for Riley Chen',
    exact: true,
  });
  await expectScreen(page, teamUrl, memberActions);
  await openPopup(memberActions, page.getByRole('menu'));
  await page.getByRole('menuitem', { name: 'Remove Riley Chen', exact: true }).click();
  await expect(page.getByText('No members on this team.', { exact: true })).toBeVisible();
});
