import { expect, test, type Page } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { hiringOrigin } from './environment';
import { register } from './identity';
import type { components } from '../../packages/api-client/src/generated/api';
type Criterion = components['schemas']['CriterionDetail'];
type Person = components['schemas']['PersonDetail'];
type Profile = components['schemas']['InterviewerExpertiseDetail'];
test.use({ actionTimeout: 15_000 });
test('Opening interviewer pool selects Personnel registry qualifications and complementary coverage on desktop and mobile', async ({
  page,
  context,
}) => {
  test.setTimeout(240_000);
  await mkdir('.artifacts/hiring/interviewers', { recursive: true });
  const stamp = Date.now();
  await page.goto('/');
  await register(page, `registry-owner-${stamp}`);
  await page.getByLabel('Organization name', { exact: true }).fill(`Registry workspace ${stamp}`);
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: `Registry workspace ${stamp}`, exact: true }),
  ).toBeVisible();
  const organizationSlug = new URL(page.url()).pathname.split('/').at(-1)!;
  await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
  await page.getByRole('button', { name: 'New role', exact: true }).click();
  const role = page.getByRole('dialog', { name: 'New role', exact: true });
  await role.getByLabel('Role name', { exact: true }).fill('Hiring preparation');
  for (const permission of [
    'Maintain Hiring criteria (includes publishing)',
    'Maintain Hiring opening types (includes publishing)',
    'Maintain Hiring openings',
    'Manage Hiring interviewer registry',
    'Manage people (includes viewing)',
  ]) {
    await role.getByRole('checkbox', { name: permission, exact: true }).check();
  }
  await role.getByRole('button', { name: 'Save role', exact: true }).click();
  const details = page.getByRole('region', { name: 'Role details', exact: true });
  await details
    .getByRole('combobox', { name: 'Organization member', exact: true })
    .fill(`registry-owner-${stamp}`);
  await page.getByRole('option', { name: new RegExp(`registry-owner-${stamp}`) }).click();
  await details.getByRole('button', { name: 'Assign role', exact: true }).click();
  await expect(details.getByRole('status')).toContainText('Role membership updated.');
  const hiring = await context.newPage();
  await hiring.goto(hiringOrigin);
  await expect(hiring).toHaveURL(`${hiringOrigin}/organizations/${organizationSlug}/criteria`);
  // Exercise native scroll locking with classic scrollbars, as on the desktop browser.
  await hiring.addStyleTag({ content: 'body { min-height: 200vh; }' });
  const header = hiring.getByTestId('topbar-account');
  const beforeMenu = await header.boundingBox();
  for (const name of ['Apps', 'Open navigation']) {
    // The modal navigation sheet hides its trigger from the accessibility tree while open.
    const trigger = hiring.getByRole('button', { name, exact: true, includeHidden: true });
    const popup = hiring.getByRole(name === 'Apps' ? 'menu' : 'dialog');
    await trigger.click();
    await expect(trigger).toHaveAttribute('aria-expanded', 'true');
    await expect(popup).toBeVisible();
    await expect.poll(async () => (await header.boundingBox())!.x).toBeCloseTo(beforeMenu!.x, 0);
    await popup.press('Escape');
    await expect(popup).toBeHidden();
    await expect(trigger).toHaveAttribute('aria-expanded', 'false');
    await expect.poll(async () => (await header.boundingBox())!.x).toBeCloseTo(beforeMenu!.x, 0);
  }
  const session = (await (await hiring.request.get(`${hiringOrigin}/api/session`)).json()) as {
    csrfToken: string;
  };
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const root = `${hiringOrigin}/api/organizations/${organizationSlug}`;
  const prefix = `${root}/hiring`;
  const criteria: Criterion[] = [];
  for (const name of [
    'Testing',
    'Requirements',
    ...Array.from(
      { length: 8 },
      (_, i) => `Additional qualification ${i + 1} for engineering interviews`,
    ),
  ]) {
    const created = (await (
      await hiring.request.post(`${prefix}/criteria`, { headers })
    ).json()) as Criterion;
    const saved = await hiring.request.put(`${prefix}/criteria/${created.slug}/draft`, {
      headers,
      data: {
        expectedVersion: created.version,
        context: '',
        content: { ...created.draft!.content, name },
      },
    });
    expect(saved.ok()).toBe(true);
    criteria.push((await saved.json()) as Criterion);
  }
  for (const name of ['Technical interviewer', 'PM interviewer']) {
    const created = await hiring.request.post(`${root}/personnel/people`, {
      headers,
      data: { displayName: name, contactEmail: null },
    });
    expect(created.ok()).toBe(true);
    const person = (await created.json()) as Person;
    expect(
      (
        await hiring.request.post(`${root}/personnel/people/${person.slug}/apply`, {
          headers,
          data: { expectedVersion: person.version },
        })
      ).ok(),
    ).toBe(true);
  }
  const registryUrl = `${hiringOrigin}/organizations/${organizationSlug}/interviewers`;
  await hiring.getByRole('button', { name: 'Open navigation', exact: true }).click();
  await hiring.getByRole('link', { name: 'Interviewer registry', exact: true }).click();
  await expect(
    hiring.getByRole('heading', { name: 'Interviewer registry', exact: true }),
  ).toBeVisible();
  const addQualification = async (
    editor: ReturnType<Page['getByRole']>,
    name: string,
    level: string,
  ) => {
    await editor
      .getByRole('combobox', { name: 'Add an existing criterion', exact: true })
      .fill(name);
    await hiring.getByRole('option', { name, exact: true }).click();
    await editor.getByRole('combobox', { name: 'Criterion revision', exact: true }).click();
    await expect(hiring.getByRole('option', { name: /Revision 1/ })).toContainText('Updated');
    await hiring.getByRole('option', { name: /Revision 1/ }).click();
    await editor.getByRole('button', { name: 'Add criterion', exact: true }).click();
    const qualification = editor
      .getByRole('region', { name: 'Assessment qualification', exact: true })
      .filter({ hasText: name });
    await qualification
      .getByRole('combobox', { name: 'Qualified to assess through', exact: true })
      .click();
    await hiring.getByRole('option', { name: level, exact: true }).click();
  };
  for (const [name, criterion] of [
    ['Technical interviewer', 'Testing'],
    ['PM interviewer', 'Requirements'],
  ] as const) {
    await hiring.getByRole('button', { name: 'Register interviewer', exact: true }).click();
    const registration = hiring.getByRole('dialog', { name: 'Register interviewer', exact: true });
    await registration.getByRole('combobox', { name: 'Personnel record', exact: true }).fill(name);
    await hiring.getByRole('option', { name: new RegExp(name) }).click();
    await registration.getByRole('button', { name: 'Register interviewer', exact: true }).click();
    const editor = hiring.getByRole('main');
    await expect(editor.getByRole('heading', { name, exact: true })).toBeVisible();
    await expect(hiring).toHaveURL(new RegExp(`/interviewers/[^/]+$`));
    await addQualification(editor, criterion, 'Expert');
    await editor.getByLabel('Expertise notes', { exact: true }).fill(`Can assess ${criterion}.`);
    if (name === 'Technical interviewer') {
      await editor
        .getByLabel('Technologies and specialisms for this criterion', { exact: true })
        .fill('Node.js backend; not Python/Java/.NET.');
      await editor
        .getByLabel('Technologies and specialisms', { exact: true })
        .fill('.NET\nReact\nAngular');
      await editor.getByRole('link', { name: 'Interviewer registry', exact: true }).click();
      await hiring
        .getByRole('alertdialog')
        .getByRole('button', { name: 'Stay on this page', exact: true })
        .click();
      await expect(editor.getByLabel('Expertise notes', { exact: true })).toHaveValue(
        'Can assess Testing.',
      );
    }
    await hiring.screenshot({
      path: `.artifacts/hiring/interviewers/qualification-${criterion}.png`,
      fullPage: true,
    });
    await editor.getByRole('button', { name: 'Save expertise', exact: true }).click();
    await expect(
      editor.getByRole('status').filter({ hasText: /^(Unsaved changes|Saving…|Request failed)$/ }),
    ).toHaveCount(0);
    await expect(editor.getByLabel('Expertise notes', { exact: true })).toBeEnabled();
    await expect(
      editor.getByRole('button', { name: 'Save expertise', exact: true }),
    ).toBeDisabled();
    await editor.getByRole('link', { name: 'Interviewer registry', exact: true }).click();
    await expect(hiring).toHaveURL(registryUrl);
  }
  const registered = (await (
    await hiring.request.get(`${prefix}/interviewers`)
  ).json()) as components['schemas']['PagedResultOfInterviewerExpertiseDetail'];
  const technical = registered.items.find(
    (profile) => profile.displayName === 'Technical interviewer',
  )!;
  const qualifications = [...technical.criteria.map((item) => item.qualification)];
  for (const criterion of criteria.slice(2)) {
    const source = (await (
      await hiring.request.get(`${prefix}/interviewers/qualification-source/${criterion.slug}/1`)
    ).json()) as components['schemas']['InterviewerQualificationSource'];
    qualifications.push({
      criterionSlug: criterion.slug,
      revision: 1,
      maximumLevelKey: criterion.draft!.content.levels.at(-1)!.key,
      rubricFingerprint: source.rubricFingerprint,
    });
  }
  expect(
    (
      await hiring.request.put(`${prefix}/interviewers/${technical.personSlug}`, {
        headers,
        data: {
          expectedVersion: technical.version,
          isAcceptingInterviews: true,
          qualifications,
          technologies: technical.technologies,
          notes: technical.notes,
        },
      })
    ).ok(),
  ).toBe(true);
  await hiring.reload();
  const registryTable = hiring.getByRole('table', { name: 'Interviewer registry', exact: true });
  await expect(registryTable.getByText('Additional qualification 8', { exact: false })).toHaveCount(
    1,
  );
  expect(
    await registryTable.evaluate(
      (element) => element.scrollWidth <= element.parentElement!.clientWidth,
    ),
  ).toBe(true);
  await hiring.screenshot({ path: '.artifacts/hiring/interviewers/registry.png', fullPage: true });
  const profiles = (await (
    await hiring.request.get(`${prefix}/interviewers`)
  ).json()) as components['schemas']['PagedResultOfInterviewerExpertiseDetail'];
  expect(profiles.items).toHaveLength(2);
  const tech = profiles.items.find((x) => x.displayName === 'Technical interviewer')!;
  const created = (await (
    await hiring.request.post(`${prefix}/openings`, { headers })
  ).json()) as components['schemas']['OpeningDetail'];
  const saved = await hiring.request.put(`${prefix}/openings/${created.slug}/draft`, {
    headers,
    data: {
      expectedVersion: created.version,
      expectedSourceVersion: created.sourceVersion,
      content: {
        ...created.draft,
        name: 'Fullstack engineer',
        additionalCriteria: criteria
          .slice(0, 2)
          .map((x) => ({ criterionSlug: x.slug, revision: 1 })),
        requirements: [
          {
            criterionSlug: criteria[0]!.slug,
            targetLevelKey: criteria[0]!.draft!.content.levels.at(-1)!.key,
            priority: null,
            assessmentNotes: '',
            isExcluded: false,
          },
        ],
      },
    },
  });
  expect(saved.ok()).toBe(true);
  const opening = (await saved.json()) as components['schemas']['OpeningDetail'];
  const url = `${hiringOrigin}/organizations/${organizationSlug}/openings/${opening.slug}`;
  await hiring.goto(url);
  await hiring.getByRole('tab', { name: 'Interviewers', exact: true }).click();
  await expect(hiring.getByText('2 criteria need coverage', { exact: true })).toBeVisible();
  const add = async (name: string) => {
    await hiring.getByRole('combobox', { name: 'Registered interviewer', exact: true }).fill(name);
    await expect(hiring.getByRole('option', { name: new RegExp(name) })).toContainText(
      '1 of 2 criteria',
    );
    await hiring.getByRole('option', { name: new RegExp(name) }).click();
    await hiring.getByRole('button', { name: 'Add interviewer', exact: true }).click();
    await expect(
      hiring
        .getByRole('table', { name: 'Interviewers', exact: true })
        .getByRole('button', { name, exact: true }),
    ).toBeVisible();
  };
  await add('Technical interviewer');
  await expect(hiring.getByText('1 criterion needs coverage', { exact: true })).toBeVisible();
  await add('PM interviewer');
  await expect(
    hiring.getByText('Every included criterion has qualified coverage', { exact: true }),
  ).toBeVisible();
  await hiring.screenshot({ path: '.artifacts/hiring/interviewers/desktop.png', fullPage: true });
  await hiring
    .getByRole('table', { name: 'Interviewers', exact: true })
    .getByRole('row')
    .filter({ hasText: 'Technical interviewer' })
    .getByRole('cell')
    .nth(1)
    .click();
  const editor = hiring.getByRole('dialog', { name: 'Technical interviewer', exact: true });
  await editor.getByRole('checkbox', { name: 'Accepting interviews', exact: true }).uncheck();
  await editor.getByRole('button', { name: 'Save expertise', exact: true }).click();
  await expect(editor).toHaveCount(0);
  await expect(hiring.getByText('1 criterion needs coverage', { exact: true })).toBeVisible();
  await hiring.goto(registryUrl);
  await hiring
    .getByRole('table')
    .getByRole('link', { name: 'Technical interviewer', exact: true })
    .click();
  const profilePage = hiring.getByRole('main');
  await expect(
    profilePage.getByRole('heading', { name: 'Technical interviewer', exact: true }),
  ).toBeVisible();
  await profilePage.getByRole('checkbox', { name: 'Accepting interviews', exact: true }).check();
  await profilePage.getByRole('button', { name: 'Save expertise', exact: true }).click();
  await expect(
    profilePage
      .getByRole('status')
      .filter({ hasText: /^(Unsaved changes|Saving…|Request failed)$/ }),
  ).toHaveCount(0);
  await expect(profilePage.getByLabel('Expertise notes', { exact: true })).toBeEnabled();
  await expect(
    profilePage.getByRole('button', { name: 'Save expertise', exact: true }),
  ).toBeDisabled();
  await hiring.goto(url);
  await hiring.getByRole('tab', { name: 'Interviewers', exact: true }).click();
  await expect(
    hiring.getByText('Every included criterion has qualified coverage', { exact: true }),
  ).toBeVisible();
  // A changed rubric requires explicit qualification review, including when its revision number stays the same.
  const changedRubric = await hiring.request.put(`${prefix}/criteria/${criteria[0]!.slug}/draft`, {
    headers,
    data: {
      expectedVersion: criteria[0]!.version,
      context: '',
      content: { ...criteria[0]!.draft!.content, description: 'Updated assessment expectations' },
    },
  });
  expect(changedRubric.ok()).toBe(true);
  await hiring.reload();
  await hiring.getByRole('tab', { name: 'Interviewers', exact: true }).click();
  await expect(
    hiring
      .getByRole('table', { name: 'Assessment coverage', exact: true })
      .getByText('Qualification needs review', { exact: true }),
  ).toBeVisible();
  await hiring
    .getByRole('table', { name: 'Interviewers', exact: true })
    .getByRole('button', { name: 'Technical interviewer', exact: true })
    .click();
  await expect(
    editor.getByText(
      'This rubric changed. Review the requirements and explicitly confirm the qualification.',
      { exact: true },
    ),
  ).toBeVisible();
  await expect(editor.getByText('Updated assessment expectations', { exact: true })).toBeVisible();
  await editor.getByRole('button', { name: 'Confirm qualification', exact: true }).click();
  await editor.getByRole('button', { name: 'Save expertise', exact: true }).click();
  await expect(editor).toHaveCount(0);
  await expect(
    hiring.getByText('Every included criterion has qualified coverage', { exact: true }),
  ).toBeVisible();
  await hiring.setViewportSize({ width: 390, height: 844 });
  const mobile = hiring.getByRole('article', { name: 'Technical interviewer', exact: true });
  await mobile.getByText('.NET', { exact: true }).click();
  await expect(editor).toBeVisible();
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await editor.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(
    editor.getByText('Interviewer profile updated', { exact: true }).first(),
  ).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/interviewers/mobile-expertise-history.png',
    fullPage: true,
  });
  await editor.getByRole('button', { name: 'Close', exact: true }).click();
  await hiring.screenshot({ path: '.artifacts/hiring/interviewers/mobile.png', fullPage: true });
  const current = (await (
    await hiring.request.get(`${prefix}/interviewers/${tech.personSlug}`)
  ).json()) as Profile;
  expect(
    (
      await hiring.request.put(`${prefix}/interviewers/${tech.personSlug}`, {
        data: {
          expectedVersion: current.version,
          isAcceptingInterviews: true,
          qualifications: [],
          technologies: [],
          notes: '',
        },
      })
    ).status(),
  ).toBe(400);
  expect(
    (
      (await (
        await hiring.request.get(`${prefix}/openings/${opening.slug}`)
      ).json()) as components['schemas']['OpeningDetail']
    ).version,
  ).toBe(opening.version);
  // Update a qualification and its Opening reference in place, without deleting either.
  await hiring.setViewportSize({ width: 1280, height: 900 });
  let criterion = (await (
    await hiring.request.get(`${prefix}/criteria/${criteria[0]!.slug}`)
  ).json()) as Criterion;
  criterion = (await (
    await hiring.request.put(`${prefix}/criteria/${criterion.slug}/draft`, {
      headers,
      data: {
        expectedVersion: criterion.version,
        context: '',
        content: {
          ...criterion.draft!.content,
          levels: criterion.draft!.content.levels.map((level) => ({
            ...level,
            description: `Evidence for ${level.label}`,
          })),
        },
      },
    })
  ).json()) as Criterion;
  for (const operation of ['publish', 'revise', 'publish']) {
    const response = await hiring.request.post(
      `${prefix}/criteria/${criterion.slug}/${operation}`,
      { headers, data: { expectedVersion: criterion.version } },
    );
    expect(response.ok()).toBe(true);
    criterion = (await response.json()) as Criterion;
  }
  await hiring.reload();
  await hiring.getByRole('tab', { name: 'Interviewers', exact: true }).click();
  await hiring
    .getByRole('table', { name: 'Interviewers', exact: true })
    .getByRole('button', { name: 'Technical interviewer', exact: true })
    .click();
  const qualification = editor
    .getByRole('region', { name: 'Assessment qualification', exact: true })
    .filter({ hasText: 'Testing' });
  await expect(qualification).toContainText('This criterion has a newer published revision (2).');
  await qualification.getByRole('combobox', { name: 'Criterion revision', exact: true }).click();
  await hiring.getByRole('option', { name: /Revision 2.*Published/ }).click();
  await expect(editor.getByRole('button', { name: 'Save expertise', exact: true })).toBeDisabled();
  await qualification
    .getByRole('combobox', { name: 'Qualified to assess through', exact: true })
    .click();
  await hiring.getByRole('option', { name: 'Expert', exact: true }).click();
  await editor.getByRole('button', { name: 'Save expertise', exact: true }).click();
  await expect(editor).toHaveCount(0);
  await expect(
    hiring.getByRole('table', { name: 'Assessment coverage', exact: true }),
  ).toContainText(
    'Technical interviewer is qualified on revision 2; this Opening uses revision 1.',
  );
  await hiring.getByRole('tab', { name: 'Definition', exact: true }).click();
  await hiring.getByRole('button', { name: 'Testing', exact: true }).click();
  const requirement = hiring.getByRole('region', { name: 'Testing', exact: true });
  await expect(requirement).toContainText('This criterion has a newer published revision (2).');
  await hiring.screenshot({
    path: '.artifacts/hiring/interviewers/newer-revision.png',
    fullPage: true,
  });
  await requirement
    .getByRole('combobox', { name: 'Change revision for Testing', exact: true })
    .click();
  await hiring.getByRole('option', { name: /Revision 2.*Published/ }).click();
  await expect
    .poll(async () => {
      const updated = (await (
        await hiring.request.get(`${prefix}/openings/${opening.slug}`)
      ).json()) as components['schemas']['OpeningDetail'];
      return updated.source.criteria.find((item) => item.criterionSlug === criterion.slug)
        ?.revision;
    })
    .toBe(2);
  await hiring
    .getByRole('dialog', { name: 'Testing', exact: true })
    .getByRole('button', { name: 'Close', exact: true })
    .click();
  await hiring.getByRole('tab', { name: 'Interviewers', exact: true }).click();
  await expect(
    hiring.getByText('Every included criterion has qualified coverage', { exact: true }),
  ).toBeVisible();
});
