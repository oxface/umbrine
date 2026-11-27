import { createOrganization } from '../organizations';
import { expectScreen } from '../readiness';
import { expect, test } from '../fixtures';
import { mkdir } from 'node:fs/promises';
import { employeeOrigin, hiringOrigin } from '../environment';
import { register } from '../identity';
import { readMail } from '../mail';
import type { components } from '../../../packages/api-client/src/generated/api';
type Preparation = components['schemas']['OpeningPreparationDetail'];
type Opening = components['schemas']['OpeningDetail'];
type Criterion = components['schemas']['CriterionDetail'];
type Person = components['schemas']['PersonDetail'];

test('Opening preparation coordinates Personnel responsibilities and records advisory review on desktop and mobile', async ({
  page,
  context,
}, testInfo) => {
  test.setTimeout(240_000);
  await mkdir('.artifacts/hiring/preparation', { recursive: true });
  const stamp = Date.now();
  const username = `preparation-owner-${stamp}`;
  await page.goto('/');
  await register(page, username);
  const slug = await createOrganization(page, `Review workspace ${stamp}`);
  await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
  await page.getByRole('button', { name: 'New role', exact: true }).click();
  const role = page.getByRole('dialog', { name: 'New role', exact: true });
  await role.getByLabel('Role name', { exact: true }).fill('Opening preparation');
  for (const permission of [
    'Maintain Hiring criteria (includes publishing)',
    'Maintain Hiring openings',
    'View Hiring opening types',
    'Review assigned Hiring Opening preparation (includes viewing)',
    'Manage people (includes viewing)',
    'Link Personnel accounts',
  ]) {
    await role.getByRole('checkbox', { name: permission, exact: true }).check();
  }
  await role.getByRole('button', { name: 'Save role', exact: true }).click();
  const details = page.getByRole('region', { name: 'Role details', exact: true });
  await details.getByRole('combobox', { name: 'Organization member', exact: true }).fill(username);
  await page.getByRole('option', { name: new RegExp(username) }).click();
  await details.getByRole('button', { name: 'Assign role', exact: true }).click();
  await expect(details.getByRole('status')).toContainText('Role membership updated.');
  const hiring = await context.newPage();
  await hiring.goto(hiringOrigin);
  await expectScreen(
    hiring,
    `${hiringOrigin}/organizations/${slug}/criteria`,
    hiring.getByRole('heading', { name: 'Assessment criteria', exact: true }),
  );
  const session = (await (await hiring.request.get(`${hiringOrigin}/api/session`)).json()) as {
    csrfToken: string;
    user: { id: string };
  };
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const root = `${hiringOrigin}/api/organizations/${slug}`;
  const prefix = `${root}/hiring`;
  const people: Person[] = [];
  for (const name of ['Avery Reviewer', 'Robin Coordinator']) {
    const created = (await (
      await hiring.request.post(`${root}/personnel/people`, {
        headers,
        data: { displayName: name, contactEmail: null },
      })
    ).json()) as Person;
    let person = (await (
      await hiring.request.post(`${root}/personnel/people/${created.slug}/apply`, {
        headers,
        data: { expectedVersion: created.version },
      })
    ).json()) as Person;
    if (name === 'Avery Reviewer') {
      const response = await hiring.request.put(`${root}/personnel/people/${person.slug}/account`, {
        headers,
        data: { userId: session.user.id, expectedVersion: person.version },
      });
      expect(response.ok()).toBe(true);
      person = (await response.json()) as Person;
    }
    people.push(person);
  }
  let criterion = (await (
    await hiring.request.post(`${prefix}/criteria`, { headers })
  ).json()) as Criterion;
  criterion = (await (
    await hiring.request.put(`${prefix}/criteria/${criterion.slug}/draft`, {
      headers,
      data: {
        expectedVersion: criterion.version,
        context: '',
        content: { ...criterion.draft!.content, name: 'Testing' },
      },
    })
  ).json()) as Criterion;
  let opening = (await (
    await hiring.request.post(`${prefix}/openings`, { headers })
  ).json()) as Opening;
  opening = (await (
    await hiring.request.put(`${prefix}/openings/${opening.slug}/draft`, {
      headers,
      data: {
        expectedVersion: opening.version,
        expectedSourceVersion: opening.sourceVersion,
        content: {
          ...opening.draft,
          name: 'Backend engineer',
          additionalCriteria: [{ criterionSlug: criterion.slug, revision: 1 }],
        },
      },
    })
  ).json()) as Opening;
  const url = `${hiringOrigin}/organizations/${slug}/openings/${opening.slug}`;
  const endpoint = `${prefix}/openings/${opening.slug}`;
  const preparation = async () =>
    (await (await hiring.request.get(`${endpoint}/preparation`)).json()) as Preparation;
  await hiring.goto(url);
  await expect(hiring.getByText('Not reviewed', { exact: true }).first()).toBeVisible();
  await hiring.getByRole('tab', { name: 'Team and review', exact: true }).click();
  const team = hiring.getByRole('region', { name: 'Team and review', exact: true });
  for (const [label, person] of [
    ['Hiring coordinator', 'Robin Coordinator'],
    ['Opening reviewer', 'Avery Reviewer'],
  ]) {
    await team.getByRole('combobox', { name: label!, exact: true }).fill(person!);
    await hiring.getByRole('option', { name: new RegExp(person!) }).click();
  }
  await team.getByRole('button', { name: 'Save team', exact: true }).click();
  await expect.poll(async () => (await preparation()).canReview).toBe(true);
  const notificationsUrl = `${employeeOrigin}/organizations/${slug}/notifications`;
  await hiring.goto(notificationsUrl);
  const openingNotice = hiring.getByRole('link', { name: 'Open Hiring details', exact: true });
  await expectScreen(hiring, notificationsUrl, openingNotice);
  const preparationLink = `${url}?tab=preparation`;
  await expect(openingNotice).toHaveAttribute('href', preparationLink);
  await readMail(
    hiring,
    `${username}@example.test`,
    /^Opening preparation ready for review$/,
    preparationLink,
  );
  await hiring.screenshot({
    path: testInfo.outputPath('opening-review-notification.png'),
    fullPage: true,
  });
  await openingNotice.click();
  await expectScreen(hiring, preparationLink, team);
  await team.getByRole('button', { name: 'Review current setup', exact: true }).click();
  await team
    .getByLabel('Review comment', { exact: true })
    .fill('Reviewed the assessment scope and rubric.');
  await team.getByRole('button', { name: 'Record preparation review', exact: true }).click();
  await expect(team.getByText('Reviewed', { exact: true })).toBeVisible();
  const first = await preparation();
  expect(first.lastReview?.reviewerUserId).toBe(session.user.id);
  expect(first.openingVersion).toBe(opening.version);
  await hiring.screenshot({
    path: '.artifacts/hiring/preparation/reviewed-desktop.png',
    fullPage: true,
  });
  // A review advances preparation's version, but does not prevent later team-only edits.
  await team.getByRole('button', { name: 'Clear assignment', exact: true }).first().click();
  await team.getByRole('button', { name: 'Save team', exact: true }).click();
  await expect.poll(async () => (await preparation()).coordinator).toBeNull();
  await expect(team.getByText('Reviewed', { exact: true })).toBeVisible();
  await hiring.getByRole('tab', { name: 'Definition', exact: true }).click();
  await hiring.getByLabel('Opening name', { exact: true }).fill('Backend engineer · updated title');
  await expect
    .poll(async () => (await preparation()).openingVersion)
    .not.toBe(first.openingVersion);
  expect((await preparation()).status).toBe('Reviewed');
  await hiring.getByRole('button', { name: 'Testing', exact: true }).click();
  await hiring
    .getByRole('region', { name: 'Testing', exact: true })
    .getByRole('combobox', { name: 'Priority', exact: true })
    .click();
  await hiring.getByRole('option', { name: 'High', exact: true }).click();
  await hiring
    .getByRole('dialog', { name: 'Testing', exact: true })
    .getByRole('button', { name: 'Close', exact: true })
    .click();
  await expect.poll(async () => (await preparation()).status).toBe('ChangedSinceReview');
  await hiring.getByRole('tab', { name: 'Team and review', exact: true }).click();
  await expect(team.getByText('Changed since review', { exact: true })).toBeVisible();
  await expect(
    team.getByText('Reviewed the assessment scope and rubric.', { exact: true }),
  ).toBeVisible();
  await team.getByRole('button', { name: 'Review current setup', exact: true }).click();
  await team
    .getByLabel('Review comment', { exact: true })
    .fill('Draft comment retained when the setup changes.');
  // A stale preparation must not silently be acknowledged by background query updates.
  criterion = (await (
    await hiring.request.get(`${prefix}/criteria/${criterion.slug}`)
  ).json()) as Criterion;
  const changedRubric = await hiring.request.put(`${prefix}/criteria/${criterion.slug}/draft`, {
    headers,
    data: {
      expectedVersion: criterion.version,
      context: '',
      content: { ...criterion.draft!.content, description: 'Changed testing expectations' },
    },
  });
  expect(changedRubric.ok()).toBe(true);
  await expect(team.getByRole('button', { name: 'Review current setup', exact: true })).toBeVisible(
    { timeout: 15_000 },
  );
  await team.getByRole('button', { name: 'Review current setup', exact: true }).click();
  await expect(team.getByLabel('Review comment', { exact: true })).toHaveValue(
    'Draft comment retained when the setup changes.',
  );
  await team.getByRole('button', { name: 'Record preparation review', exact: true }).click();
  await expect(team.getByText('Reviewed', { exact: true })).toBeVisible();
  await hiring.setViewportSize({ width: 390, height: 844 });
  await expect(
    team.getByRole('combobox', { name: 'Hiring coordinator', exact: true }),
  ).toBeVisible();
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await hiring.screenshot({
    path: '.artifacts/hiring/preparation/reviewed-mobile.png',
    fullPage: true,
  });
  await hiring.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(
    hiring.getByText('Opening preparation reviewed', { exact: true }).first(),
  ).toBeVisible();
  const current = await preparation();
  expect(
    (
      await hiring.request.post(`${endpoint}/preparation/reviews`, {
        data: {
          expectedVersion: current.version,
          expectedOpeningVersion: current.openingVersion,
          expectedSourceVersion: current.sourceVersion,
          expectedFingerprint: current.currentFingerprint,
          comment: '',
        },
      })
    ).status(),
  ).toBe(400);
});
