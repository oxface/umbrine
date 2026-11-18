import { expectScreen, openPopup } from '../readiness';
import { hiringOrigin } from '../environment';
import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { register } from '../identity';
import { fundOrganization } from '../workforce';

test('Hiring criterion authoring, private checkpoint resumption, explicit application and published revisions', async ({
  page,
  context,
  browser,
}) => {
  test.setTimeout(180_000);
  await mkdir('.artifacts/hiring', { recursive: true });
  const stamp = Date.now();
  const username = `criterion-owner-${stamp}`;
  await page.goto('/');
  await register(page, username);
  await page.getByLabel('Organization name', { exact: true }).fill(`Hiring ${stamp}`);
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expect(page.getByRole('heading', { name: `Hiring ${stamp}`, exact: true })).toBeVisible();
  const slug = new URL(page.url()).pathname.split('/').at(-1)!;
  await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
  await page.getByRole('button', { name: 'New role', exact: true }).click();
  const role = page.getByRole('dialog', { name: 'New role', exact: true });
  await role.getByLabel('Role name', { exact: true }).fill('Hiring maintainer');
  await role
    .getByRole('checkbox', { name: 'Maintain Hiring criteria (includes publishing)', exact: true })
    .check();
  await role.getByRole('button', { name: 'Save role', exact: true }).click();
  const details = page.getByRole('region', { name: 'Role details', exact: true });
  await details.getByRole('combobox', { name: 'Organization member', exact: true }).fill(username);
  await page.getByRole('option', { name: new RegExp(username) }).click();
  await details.getByRole('button', { name: 'Assign role', exact: true }).click();
  await expect(details.getByRole('status')).toContainText('Role membership updated.');

  await fundOrganization(browser, slug);
  const hiring = await context.newPage();
  await hiring.goto(hiringOrigin);
  await expectScreen(
    hiring,
    `${hiringOrigin}/organizations/${slug}/criteria`,
    hiring.getByRole('heading', { name: 'Assessment criteria', exact: true }),
  );
  await hiring.getByLabel('State', { exact: true }).click();
  const stateOption = hiring.getByRole('option', { name: 'Has published revision', exact: true });
  await expect(stateOption).toBeVisible();
  expect(await stateOption.evaluate((node) => node.scrollWidth <= node.clientWidth)).toBe(true);
  await hiring.keyboard.press('Escape');
  await hiring.getByRole('button', { name: 'New criterion', exact: true }).click();
  const definition = hiring.getByRole('region', { name: 'Definition', exact: true });
  await expect.poll(async () => (await definition.boundingBox())?.width ?? 0).toBeGreaterThan(1000);
  let releaseSave: () => void = () => {};
  let saveCaptured: () => void = () => {};
  const saveGate = new Promise<void>((resolve) => {
    releaseSave = resolve;
  });
  const capturedSave = new Promise<void>((resolve) => {
    saveCaptured = resolve;
  });
  await hiring.route(
    '**/hiring/criteria/*/draft',
    async (route) => {
      const response = await route.fetch();
      saveCaptured();
      await saveGate;
      await route.fulfill({ response });
    },
    { times: 1 },
  );
  try {
    await definition.getByLabel('Criterion name', { exact: true }).fill('Human HTTP APIs');
    await definition.getByLabel('Background notes', { exact: true }).fill('Use .NET 8.');
    await capturedSave;
    // Acknowledging an older autosave must preserve edits made while its response is pending.
    await definition
      .getByLabel('Background notes', { exact: true })
      .fill('Use .NET 8. Assess observable HTTP API behavior.');
  } finally {
    releaseSave();
  }
  await expect(definition.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
  await hiring.reload();
  await expect(definition.getByLabel('Background notes', { exact: true })).toHaveValue(
    'Use .NET 8. Assess observable HTTP API behavior.',
  );
  await hiring.getByRole('button', { name: 'Publish revision', exact: true }).click();
  await expect(hiring.getByRole('alert')).toContainText('description for every level');

  const assistant = hiring.getByRole('region', { name: 'Drafting assistant', exact: true });
  await expect(assistant).toBeHidden();
  await hiring
    .getByRole('group', { name: 'Authoring layout', exact: true })
    .getByRole('button', { name: 'Split view', exact: true })
    .click();
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Draft a complete HTTP API rubric from my background notes.');
  // The mobile switch preserves the single mounted composer, including across a resize.
  const workspace = hiring.getByRole('group', { name: 'Authoring workspace', exact: true });
  await hiring.setViewportSize({ width: 390, height: 844 });
  await expect(assistant).toBeHidden();
  await expect(workspace.getByRole('button', { name: 'Assistant', exact: true })).toBeInViewport();
  await workspace.getByRole('button', { name: 'Assistant', exact: true }).click();
  await expect(assistant).toBeVisible();
  await expect.poll(async () => (await assistant.boundingBox())?.width ?? 0).toBeGreaterThan(320);
  await expect(definition).toBeHidden();
  await expect(assistant.getByLabel('Instructions', { exact: true })).toHaveValue(
    'Draft a complete HTTP API rubric from my background notes.',
  );
  await workspace.getByRole('button', { name: 'Definition', exact: true }).click();
  await expect(definition).toBeVisible();
  await expect(assistant).toBeHidden();
  await hiring.setViewportSize({ width: 1280, height: 900 });
  await expect(definition).toBeVisible();
  await expect(assistant).toBeVisible();
  await hiring.getByRole('tab', { name: 'History', exact: true }).click();
  await hiring.getByRole('tab', { name: 'Definition', exact: true }).click();
  await expect(assistant.getByLabel('Instructions', { exact: true })).toHaveValue(
    'Draft a complete HTTP API rubric from my background notes.',
  );
  let releaseResponse: () => void = () => {};
  const responseGate = new Promise<void>((resolve) => {
    releaseResponse = resolve;
  });
  await hiring.route(
    '**/hiring/criteria/*/conversations',
    async (route) => {
      const response = await route.fetch();
      await responseGate;
      await route.fulfill({ response });
    },
    { times: 1 },
  );
  try {
    await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
    await expect(
      assistant.getByRole('status').filter({ hasText: 'Preparing proposal' }),
    ).toBeVisible();
  } finally {
    releaseResponse();
  }
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeEnabled();
  await expect(definition.getByLabel('Description', { exact: true })).toHaveValue('');
  await hiring.reload();
  await hiring
    .getByRole('group', { name: 'Authoring layout', exact: true })
    .getByRole('button', { name: 'Split view', exact: true })
    .click();
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeEnabled();
  await expect(assistant.getByLabel('Drafting conversation')).toContainText(
    'Draft a complete HTTP API rubric',
  );
  await assistant.getByRole('combobox', { name: 'Change scope', exact: true }).click();
  await hiring.getByRole('option', { name: 'Description only', exact: true }).click();
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Use .NET 10 and include error handling; preserve my name.');
  await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
  await expect(assistant.getByLabel('Proposed changes')).toContainText('error handling');
  const transcript = assistant.getByLabel('Drafting conversation');
  await expect(transcript.getByText('Awaiting your review', { exact: true })).toHaveCount(2);
  await expect(
    transcript.getByRole('button', { name: 'View this proposal', exact: true }),
  ).toHaveCount(1);
  await transcript.getByRole('button', { name: 'View this proposal', exact: true }).first().click();
  await expect(
    transcript.getByText('Design and maintain HTTP APIs.', { exact: true }),
  ).toBeVisible();
  await hiring.reload();
  await hiring
    .getByRole('group', { name: 'Authoring layout', exact: true })
    .getByRole('button', { name: 'Split view', exact: true })
    .click();
  await expect(
    assistant
      .getByLabel('Drafting conversation')
      .getByRole('button', { name: 'View this proposal', exact: true }),
  ).toHaveCount(1);
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(definition.getByLabel('Description', { exact: true })).toHaveValue(
    'Design HTTP APIs with explicit error handling.',
  );
  await expect(definition.getByLabel('Criterion name', { exact: true })).toHaveValue(
    'Human HTTP APIs',
  );
  await expect(definition.getByLabel('Background notes', { exact: true })).toHaveValue(
    'Use .NET 8. Assess observable HTTP API behavior.',
  );
  const sessionResponse = await hiring.request.get(`${hiringOrigin}/api/session`);
  const session = (await sessionResponse.json()) as { csrfToken: string };
  const prefix = `${hiringOrigin}/api/organizations/${slug}/hiring/criteria`;

  // Description-only application deliberately leaves the rubric untouched.
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Draft the full rubric, keeping the criterion meaning.');
  await assistant.getByRole('combobox', { name: 'Change scope', exact: true }).click();
  await hiring.getByRole('option', { name: 'Whole criterion', exact: true }).click();
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeEnabled();
  const currentResponse = await hiring.request.get(
    `${hiringOrigin}/api${new URL(hiring.url()).pathname.replace('/criteria/', '/hiring/criteria/')}`,
  );
  const current = (await currentResponse.json()) as {
    version: number;
    draft: { content: unknown; context: string };
  };
  const intervening = await hiring.request.put(
    `${hiringOrigin}/api${new URL(hiring.url()).pathname.replace('/criteria/', '/hiring/criteria/')}/draft`,
    {
      headers: { 'X-CSRF-TOKEN': session.csrfToken },
      data: {
        content: current.draft.content,
        context: current.draft.context + ' Extra saved background.',
        expectedVersion: current.version,
      },
    },
  );
  expect(intervening.ok()).toBe(true);
  await hiring.reload();
  await hiring
    .getByRole('group', { name: 'Authoring layout', exact: true })
    .getByRole('button', { name: 'Split view', exact: true })
    .click();
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeDisabled();
  await expect(assistant.getByRole('status')).toContainText(
    'The draft or its saved sources have changed.',
  );
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Reconcile the complete rubric with the latest saved background notes.');
  await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(definition.getByLabel('None description', { exact: true })).not.toHaveValue('');
  await hiring.screenshot({ path: '.artifacts/hiring/criterion-desktop.png', fullPage: true });
  let releasePublication!: () => void;
  let capturePublication!: () => void;
  const publicationGate = new Promise<void>((resolve) => {
    releasePublication = resolve;
  });
  const publicationCaptured = new Promise<void>((resolve) => {
    capturePublication = resolve;
  });
  await hiring.route(
    '**/hiring/criteria/*/publish',
    async (route) => {
      capturePublication();
      await publicationGate;
      await route.continue();
    },
    { times: 1 },
  );
  try {
    await hiring.getByRole('button', { name: 'Publish revision', exact: true }).click();
    await publicationCaptured;
    await expect(definition.getByLabel('Criterion name', { exact: true })).toBeDisabled();
    await expect(definition.getByLabel('Background notes', { exact: true })).toBeDisabled();
    await expect(definition.getByLabel('None description', { exact: true })).toBeDisabled();
  } finally {
    releasePublication();
  }
  await expect(hiring.getByText('Revision 1 published', { exact: true })).toBeVisible();
  await expect(definition.getByRole('status').filter({ hasText: 'Draft saved' })).toHaveCount(0);
  const criterionUrl = `${hiringOrigin}${new URL(hiring.url()).pathname}`;
  await hiring.getByRole('tab', { name: 'Published revisions', exact: true }).click();
  const revisions = hiring.getByRole('table', { name: 'Published revisions', exact: true });
  await expect(revisions.getByRole('columnheader', { name: 'Published on' })).toBeVisible();
  await expect(revisions.getByRole('row').nth(1)).toContainText('Human HTTP APIs');
  const publishedResponse = await hiring.request.get(
    `${hiringOrigin}/api${new URL(criterionUrl).pathname.replace('/criteria/', '/hiring/criteria/')}`,
  );
  const published = (await publishedResponse.json()) as {
    publishedRevisions: { number: number; publishedAt: string }[];
  };
  await expect(revisions.locator('time')).toHaveAttribute(
    'datetime',
    published.publishedRevisions[0]!.publishedAt,
  );
  await hiring.screenshot({ path: '.artifacts/hiring/revisions-desktop.png', fullPage: true });
  await hiring
    .getByRole('row')
    .filter({ has: hiring.getByRole('link', { name: 'Revision 1', exact: true }) })
    .getByRole('cell')
    .nth(1)
    .click();
  await expect(
    hiring.getByRole('heading', { name: 'Published revision 1', exact: true }),
  ).toBeVisible();
  await hiring.getByRole('link', { name: 'Back to current criterion', exact: true }).click();
  await hiring.getByRole('button', { name: 'Start new revision', exact: true }).click();
  await definition.getByLabel('Criterion name', { exact: true }).fill('HTTP APIs revision two');
  await expect(definition.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
  await hiring.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(hiring.getByRole('region', { name: 'History', exact: true })).toContainText(
    'AI proposal applied to draft',
  );
  await expect(hiring.getByRole('button', { name: /Saved revision 2:/ }).first()).toBeVisible();
  await hiring.goto(`${criterionUrl}/revisions/1`);
  await expect(hiring.getByRole('heading', { name: 'Human HTTP APIs', exact: true })).toBeVisible();

  // Seed only this journey's own disposable organization, using the authenticated HTTP boundary.
  for (let index = 0; index < 26; index++) {
    const response = await hiring.request.post(prefix, {
      headers: { 'X-CSRF-TOKEN': session.csrfToken },
    });
    expect(response.ok()).toBe(true);
    const created = (await response.json()) as {
      slug: string;
      version: number;
      draft: { content: unknown };
    };
    const draft = created.draft.content as { name: string; description: string; levels: unknown[] };
    const saved = await hiring.request.put(`${prefix}/${created.slug}/draft`, {
      headers: { 'X-CSRF-TOKEN': session.csrfToken },
      data: {
        content: { ...draft, name: `Pagination ${String(index).padStart(2, '0')}` },
        context: '',
        expectedVersion: created.version,
      },
    });
    expect(saved.ok()).toBe(true);
  }
  await hiring.goto(`${hiringOrigin}/organizations/${slug}/criteria`);
  await hiring.getByLabel('Search criteria', { exact: true }).fill('Pagination');
  await expect(hiring.getByText('1–25 of 26', { exact: false })).toBeVisible();
  await hiring.getByRole('button', { name: 'Next', exact: true }).click();
  await expect(hiring.getByRole('link', { name: 'Pagination 25', exact: true })).toBeVisible();
  await hiring.getByRole('button', { name: 'Previous', exact: true }).click();
  await hiring.getByRole('button', { name: 'Name', exact: true }).click();
  await expect(
    hiring.getByRole('table', { name: 'Assessment criteria', exact: true }).getByRole('row').nth(1),
  ).toContainText('Pagination 25');
  await hiring.setViewportSize({ width: 390, height: 844 });
  await expect(hiring.getByRole('article', { name: 'Pagination 25', exact: true })).toBeVisible();
  expect(
    (await hiring.getByLabel('Search criteria', { exact: true }).boundingBox())!.width,
  ).toBeGreaterThan(200);
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await hiring.screenshot({ path: '.artifacts/hiring/criteria-mobile.png', fullPage: true });
  await hiring.goto(criterionUrl);
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await hiring.screenshot({ path: '.artifacts/hiring/criterion-mobile.png', fullPage: true });
  await expect(assistant).toBeHidden();
  await workspace.getByRole('button', { name: 'Assistant', exact: true }).click();
  await expect(definition).toBeHidden();
  await expect(assistant).toBeVisible();
  await assistant.getByLabel('Instructions', { exact: true }).fill('Keep this unsent instruction.');
  await hiring.getByRole('tab', { name: 'Published revisions', exact: true }).click();
  const revisionCard = hiring.getByRole('article', { name: 'Revision 1', exact: true });
  await expect(revisionCard).toContainText('Human HTTP APIs');
  await expect(revisionCard.locator('time')).toHaveAttribute(
    'datetime',
    published.publishedRevisions[0]!.publishedAt,
  );
  await hiring.screenshot({ path: '.artifacts/hiring/revisions-mobile.png', fullPage: true });
  await hiring.getByRole('tab', { name: 'Definition', exact: true }).click();
  await expect(assistant.getByLabel('Instructions', { exact: true })).toHaveValue(
    'Keep this unsent instruction.',
  );
  await hiring.setViewportSize({ width: 1280, height: 900 });
  await expect(definition).toBeVisible();
  await expect(assistant).toBeHidden();
  await expect.poll(async () => (await definition.boundingBox())?.width ?? 0).toBeGreaterThan(1000);
  await hiring
    .getByRole('group', { name: 'Authoring layout', exact: true })
    .getByRole('button', { name: 'Split view', exact: true })
    .click();
  await expect(assistant.getByLabel('Instructions', { exact: true })).toHaveValue(
    'Keep this unsent instruction.',
  );
  await hiring.setViewportSize({ width: 390, height: 844 });
  await expect(assistant).toBeVisible();
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await hiring.screenshot({ path: '.artifacts/hiring/assistant-mobile.png', fullPage: true });
  await assistant.getByLabel('Instructions', { exact: true }).fill('');

  // Defaults are organization-owned and apply only to newly created criteria.
  await openPopup(
    hiring.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
    hiring.getByRole('dialog'),
  );
  const navigation = hiring.getByRole('dialog', { name: 'Hiring', exact: true });
  await expect(navigation).toBeVisible();
  await expect(navigation).toHaveCSS('opacity', '1');
  await hiring.screenshot({
    path: '.artifacts/hiring/navigation-mobile.png',
    animations: 'disabled',
  });
  await navigation.getByRole('link', { name: 'Criterion defaults', exact: true }).click();
  await expect(navigation).toHaveCount(0);
  await expect(hiring.getByLabel('Level 2', { exact: true })).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/defaults-mobile.png',
    fullPage: true,
    animations: 'disabled',
  });
  await hiring.getByLabel('Level 2', { exact: true }).fill('Developing');
  await hiring.getByRole('button', { name: 'Save defaults', exact: true }).click();
  await expect(hiring.getByRole('status', { name: 'Activity', exact: true })).toContainText(
    'Changes saved',
  );
  await openPopup(
    hiring.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
    hiring.getByRole('dialog'),
  );
  await hiring
    .getByRole('dialog', { name: 'Hiring', exact: true })
    .getByRole('link', { name: 'Assessment criteria', exact: true })
    .click();
  await hiring.getByRole('button', { name: 'New criterion', exact: true }).click();
  await expect(hiring.getByRole('group', { name: 'Developing', exact: true })).toBeVisible();
  await hiring.goto(criterionUrl);
  await expect(hiring.getByRole('group', { name: 'Basic', exact: true })).toBeVisible();
  await openPopup(
    hiring.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
    hiring.getByRole('dialog'),
  );
  await expect(hiring.getByRole('dialog', { name: 'Hiring', exact: true })).toBeVisible();
  await hiring.keyboard.press('Escape');
  await expect(hiring.getByRole('dialog', { name: 'Hiring', exact: true })).toHaveCount(0);
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );

  for (const width of [640, 768, 1024]) {
    await hiring.setViewportSize({ width, height: 900 });
    expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
      true,
    );
  }

  // Multiple organizations use the shell selector rather than a second landing-page list.
  const secondOrganization = await hiring.request.post(`${hiringOrigin}/api/organizations`, {
    headers: { 'X-CSRF-TOKEN': session.csrfToken },
    data: { name: `Other ${stamp}` },
  });
  expect(secondOrganization.ok()).toBe(true);
  await hiring.goto(hiringOrigin);
  await expect(
    hiring.getByText('Choose an organization in the header to open its assessment criteria.'),
  ).toBeVisible();
  await hiring.getByRole('combobox', { name: 'Switch organization', exact: true }).click();
  await hiring.getByRole('option', { name: `Hiring ${stamp}`, exact: true }).click();
  // With no current area at the portal root, selection opens the first day-to-day work area.
  await expectScreen(
    hiring,
    `${hiringOrigin}/organizations/${slug}/openings`,
    hiring.getByRole('heading', { name: 'Openings', exact: true }),
  );
  await hiring.getByRole('combobox', { name: 'Switch organization', exact: true }).click();
  await hiring.getByRole('button', { name: 'Manage organizations', exact: true }).click();
  await expectScreen(
    hiring,
    /\/\?manage=true$/,
    hiring.getByRole('heading', { name: 'Your organizations', exact: true }),
  );
  await expect(
    hiring.getByRole('heading', { name: 'Your organizations', exact: true }),
  ).toBeVisible();
});
