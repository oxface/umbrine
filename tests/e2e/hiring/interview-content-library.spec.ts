import { expectAddress, expectScreen } from '../readiness';
import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { hiringOrigin } from '../environment';
import { register } from '../identity';
import { fundOrganization } from '../workforce';
import { setTimeout } from 'node:timers/promises';
import type { components } from '../../../packages/api-client/src/generated/api';
type Criterion = components['schemas']['CriterionDetail'];
type ContentItem = components['schemas']['InterviewContentDetail'];
type Batch = components['schemas']['InterviewContentBatch'];

test('Criterion content library creates reviewed batches, remembers personal exclusions and safely removes or archives content @smoke', async ({
  page,
  context,
  browser,
}) => {
  test.setTimeout(240000);
  await mkdir('.artifacts/hiring/interview-content-library', { recursive: true });
  const stamp = Date.now();
  const username = `library-owner-${stamp}`;
  await page.goto('/');
  await register(page, username);
  await page.getByLabel('Organization name', { exact: true }).fill(`Library ${stamp}`);
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expect(page.getByRole('heading', { name: `Library ${stamp}`, exact: true })).toBeVisible();
  const slug = new URL(page.url()).pathname.split('/').at(-1)!;
  await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
  await page.getByRole('button', { name: 'New role', exact: true }).click();
  const role = page.getByRole('dialog', { name: 'New role', exact: true });
  await role.getByLabel('Role name', { exact: true }).fill('Content author');
  for (const permission of [
    'Maintain Hiring criteria (includes publishing)',
    'Maintain Hiring interview content (includes publishing)',
  ])
    await role.getByRole('checkbox', { name: permission, exact: true }).check();
  await role.getByRole('button', { name: 'Save role', exact: true }).click();
  const details = page.getByRole('region', { name: 'Role details', exact: true });
  await details.getByRole('combobox', { name: 'Organization member', exact: true }).fill(username);
  await page.getByRole('option', { name: new RegExp(username) }).click();
  await details.getByRole('button', { name: 'Assign role', exact: true }).click();
  await expect(details.getByRole('status')).toContainText('Role membership updated.');
  await fundOrganization(browser, slug);
  const hiring = await context.newPage();
  const libraryUrl = `${hiringOrigin}/organizations/${slug}/interview-content`;
  await hiring.goto(libraryUrl);
  await expect(
    hiring.getByRole('heading', { name: 'Interview content', exact: true }),
  ).toBeVisible();
  const session = (await (await hiring.request.get(`${hiringOrigin}/api/session`)).json()) as {
    csrfToken: string;
  };
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const root = `${hiringOrigin}/api/organizations/${slug}/hiring`;
  let criterion = (await (
    await hiring.request.post(`${root}/criteria`, { headers })
  ).json()) as Criterion;
  criterion = (await (
    await hiring.request.put(`${root}/criteria/${criterion.slug}/draft`, {
      headers,
      data: {
        expectedVersion: criterion.version,
        context: '',
        content: {
          name: 'HTTP APIs',
          description: 'Design reliable HTTP APIs.',
          levels: criterion.draft!.content.levels.map((level) => ({
            ...level,
            label: level.key === 'strong' ? 'Advanced discussion' : level.label,
            description: `Observable ${level.label} API-design behavior.`,
          })),
        },
      },
    })
  ).json()) as Criterion;
  const published = await hiring.request.post(`${root}/criteria/${criterion.slug}/publish`, {
    headers,
    data: { expectedVersion: criterion.version },
  });
  expect(published.ok()).toBe(true);

  await hiring.reload();
  await hiring.getByRole('button', { name: 'Appearance', exact: true }).click();
  await hiring.getByRole('menuitemradio', { name: 'Dark', exact: true }).click();
  await hiring.keyboard.press('Escape');
  await expect(hiring.getByRole('columnheader', { name: 'Questions', exact: true })).toBeVisible();
  await expect(hiring.getByRole('columnheader', { name: 'Exercises', exact: true })).toBeVisible();
  await hiring.getByRole('link', { name: 'HTTP APIs', exact: true }).click();
  await expectScreen(
    hiring,
    new RegExp(`/interview-content/criteria/${criterion.slug}$`),
    hiring.getByRole('tab', { name: 'Draft several items', exact: true }),
  );
  // Exercise creation against a real slow response rather than relying on local server speed.
  const creationRoute = new RegExp(`/api/organizations/${slug}/hiring/interview-content(?:\\?|$)`);
  let delayedCreation = false;
  await hiring.route(creationRoute, async (route) => {
    if (route.request().method() !== 'POST') return route.fallback();
    const response = await route.fetch();
    await setTimeout(6000);
    delayedCreation = true;
    await route.fulfill({ response });
  });
  const questionCreated = hiring.waitForResponse(
    (response) =>
      response.request().method() === 'POST' &&
      response.url().split('?')[0] === `${root}/interview-content`,
  );
  await hiring.getByRole('button', { name: 'New question', exact: true }).click();
  const creation = await questionCreated;
  expect(creation.ok(), await creation.text()).toBe(true);
  expect(delayedCreation).toBe(true);
  await hiring.unroute(creationRoute);
  await expect(hiring.getByLabel('Content name', { exact: true })).toBeVisible({
    timeout: 15000,
  });
  await hiring.getByLabel('Estimated interview time (minutes)', { exact: true }).fill('8');
  await hiring
    .getByLabel('Technology context', { exact: true })
    .fill('.NET / ASP.NET Core; EF Core examples.');
  await expect(hiring.getByRole('button', { name: 'Actions', exact: true })).toBeEnabled();
  const itemSlug = new URL(hiring.url()).pathname.split('/').at(-1)!;
  let item = (await (
    await hiring.request.get(`${root}/interview-content/${itemSlug}`)
  ).json()) as ContentItem;
  expect(item.draft!.content.criteria[0]?.criterionSlug).toBe(criterion.slug);
  expect(Number(item.draft!.content.text.estimatedMinutes)).toBe(8);
  expect(item.draft!.content.text.technologyContext).toBe('.NET / ASP.NET Core; EF Core examples.');
  await hiring.getByRole('button', { name: 'Actions', exact: true }).click();
  await expect(
    hiring.getByRole('menuitem', { name: 'Don’t suggest to me', exact: true }),
  ).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/interview-content-library/actions-desktop.png',
  });
  await hiring.getByRole('menuitem', { name: 'Remove content', exact: true }).click();
  await hiring
    .getByRole('alertdialog', { name: 'Remove content', exact: true })
    .getByRole('button', { name: 'Remove content', exact: true })
    .click();
  await expectScreen(
    hiring,
    new RegExp(`/interview-content/all$`),
    hiring.getByRole('button', { name: 'New question', exact: true }),
  );
  expect((await hiring.request.get(`${root}/interview-content/${itemSlug}`)).status()).toBe(404);
  await hiring.goto(`${libraryUrl}/criteria/${criterion.slug}`);
  await hiring.getByRole('tab', { name: 'Draft several items', exact: true }).click();
  const assistant = hiring.getByRole('region', { name: 'Drafting assistant', exact: true });
  await hiring.getByLabel('Technology context', { exact: true }).fill('.NET / ASP.NET Core');
  await expect(
    assistant.getByLabel('Additional instructions (optional)', { exact: true }),
  ).toHaveValue('');
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  const selected = assistant.getByRole('checkbox', { name: /^Create draft:/ });
  await expect(selected).toHaveCount(3);
  await selected.nth(1).uncheck();
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(hiring.getByRole('heading', { name: 'Created drafts', exact: true })).toBeVisible();
  const latest = async () =>
    (await (
      await hiring.request.get(
        `${root}/interview-content/batches/latest?criterionSlug=${criterion.slug}`,
      )
    ).json()) as Batch;
  const applied = await latest();
  expect(applied.createdDrafts).toHaveLength(2);
  await hiring.getByRole('link', { name: applied.createdDrafts[0]!.name, exact: true }).click();
  const returnLink = hiring
    .getByRole('navigation', { name: 'Return to criterion interview content', exact: true })
    .getByRole('link');
  await expect(returnLink).toHaveAttribute(
    'href',
    `/organizations/${slug}/interview-content/criteria/${criterion.slug}`,
  );
  await returnLink.click();
  await expectScreen(
    hiring,
    `${libraryUrl}/criteria/${criterion.slug}`,
    hiring.getByRole('tab', { name: 'Draft several items', exact: true }),
  );
  await hiring.getByRole('tab', { name: 'Draft several items', exact: true }).click();

  const review = hiring.getByRole('region', { name: 'Created drafts', exact: true });
  const firstDraft = applied.createdDrafts[0]!;
  const secondDraft = applied.createdDrafts[1]!;
  const firstReview = review.getByRole('region', { name: firstDraft.name, exact: true });
  const secondReview = review.getByRole('region', { name: secondDraft.name, exact: true });
  await review.getByRole('button', { name: 'Select all drafts', exact: true }).click();
  await expect(firstReview.getByRole('checkbox')).toBeChecked();
  const updateFromAnotherTab = async (slug: string) => {
    const current = (await (
      await hiring.request.get(`${root}/interview-content/${slug}`)
    ).json()) as ContentItem;
    const saved = await hiring.request.put(`${root}/interview-content/${slug}/draft`, {
      headers,
      data: {
        expectedVersion: current.version,
        context: current.draft!.context,
        content: {
          ...current.draft!.content,
          text: {
            ...current.draft!.content.text,
            prompt: `${current.draft!.content.text.prompt} Explain a concrete failure.`,
          },
        },
      },
    });
    expect(saved.ok(), await saved.text()).toBe(true);
  };
  await updateFromAnotherTab(firstDraft.slug);
  // Focus refreshes must not transfer selection to an unreviewed version.
  await hiring.evaluate(() => window.dispatchEvent(new Event('visibilitychange')));
  await expect(firstReview.getByRole('checkbox')).not.toBeChecked();
  await expect(secondReview.getByRole('checkbox')).toBeChecked();
  await review.getByRole('button', { name: 'Select all drafts', exact: true }).click();
  await updateFromAnotherTab(secondDraft.slug);
  await review.getByRole('button', { name: 'Publish selected drafts', exact: true }).click();
  await expect(firstReview).toContainText('Revision 1 published');
  await expect(secondReview).toContainText('This record changed. Refresh before trying again.');
  expect(
    (
      (await (
        await hiring.request.get(`${root}/interview-content/${secondDraft.slug}`)
      ).json()) as ContentItem
    ).published,
  ).toBeNull();
  await secondReview.getByRole('button', { name: 'Reload saved version', exact: true }).click();
  await expect(secondReview).toContainText('Explain a concrete failure.');
  await expect(secondReview.getByRole('checkbox')).not.toBeChecked();
  await review.getByRole('button', { name: 'Select all drafts', exact: true }).click();
  await review.getByRole('button', { name: 'Publish selected drafts', exact: true }).click();
  await expect(secondReview).toContainText('Revision 1 published');
  await expect(
    review.getByRole('button', { name: 'Publish selected drafts', exact: true }),
  ).toBeDisabled();
  await expectAddress(hiring, `${libraryUrl}/criteria/${criterion.slug}`);
  await hiring.setViewportSize({ width: 390, height: 844 });
  await expect(review).toBeVisible();
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth > innerWidth)).toBe(
    false,
  );
  await hiring.screenshot({
    path: '.artifacts/hiring/interview-content-library/batch-publication-mobile.png',
    fullPage: true,
  });
  await hiring.setViewportSize({ width: 1280, height: 900 });

  expect(applied.technologyContext).toBe('.NET / ASP.NET Core');
  expect(applied.proposal?.items.every((item) => Number(item.text.estimatedMinutes) > 0)).toBe(
    true,
  );
  const getExclusions = async () =>
    (await (
      await hiring.request.get(
        `${root}/interview-content/exclusions?criterionSlug=${criterion.slug}`,
      )
    ).json()) as { totalCount: number | string };
  await expect.poll(async () => Number((await getExclusions()).totalCount)).toBe(1);
  await assistant.getByRole('button', { name: 'New conversation', exact: true }).click();
  await assistant
    .getByLabel('Additional instructions (optional)', { exact: true })
    .fill('Draft other questions, respecting existing content and my exclusions.');
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(selected).toHaveCount(3);
  // A failed Apply must not leave its error on screen after a successful Discard.
  await hiring.route(
    '**/interview-content/batches/*/apply',
    (route) =>
      route.fulfill({ status: 409, json: { type: 'urn:umbrine:problem:record.conflict' } }),
    { times: 1 },
  );
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(assistant).toContainText('This record changed. Refresh before trying again.');
  await assistant.getByRole('button', { name: 'Discard proposal', exact: true }).click();
  await expect.poll(async () => Number((await getExclusions()).totalCount)).toBe(4);
  await expect(assistant).not.toContainText('This record changed. Refresh before trying again.');
  expect((await latest()).status).toBe('discarded');
  await hiring.getByRole('tab', { name: 'My exclusions', exact: true }).click();
  await hiring.getByRole('button', { name: 'Suggest again', exact: true }).first().click();
  await expect.poll(async () => Number((await getExclusions()).totalCount)).toBe(3);
  const adoptedSlug = applied.createdDrafts[0]!.slug;
  await hiring.goto(`${libraryUrl}/${adoptedSlug}`);
  await expect(hiring.getByText('Revision 1 published', { exact: true })).toBeVisible();
  await hiring.getByRole('button', { name: 'Actions', exact: true }).click();
  await hiring.getByRole('menuitem', { name: 'Remove content', exact: true }).click();
  await hiring
    .getByRole('alertdialog', { name: 'Remove content', exact: true })
    .getByRole('button', { name: 'Remove content', exact: true })
    .click();
  await expect(
    hiring.getByRole('status').filter({ hasText: 'This content is archived.' }),
  ).toBeVisible();
  item = (await (
    await hiring.request.get(`${root}/interview-content/${adoptedSlug}`)
  ).json()) as ContentItem;
  expect(item.isArchived).toBe(true);
  expect(item.published?.number).toBe(1);
  await hiring.getByRole('button', { name: 'Actions', exact: true }).click();
  await hiring.getByRole('menuitem', { name: 'Restore content', exact: true }).click();
  await expect(hiring.getByText('Revision 1 published', { exact: true })).toBeVisible();
  await hiring.getByRole('button', { name: 'Actions', exact: true }).click();
  await hiring.getByRole('menuitem', { name: 'Don’t suggest to me', exact: true }).click();
  const exclusionDialog = hiring.getByRole('alertdialog', {
    name: 'Don’t suggest to me',
    exact: true,
  });
  await exclusionDialog
    .getByLabel('Reason (optional)', { exact: true })
    .fill('Prefer another angle.');
  await exclusionDialog.getByRole('button', { name: 'Don’t suggest to me', exact: true }).click();
  await expect(
    hiring.getByRole('status').filter({ hasText: 'This content is in your personal exclusions.' }),
  ).toBeVisible();
  await hiring.goto(`${libraryUrl}/criteria/${criterion.slug}`);
  await hiring.setViewportSize({ width: 390, height: 844 });
  await expect(hiring.getByRole('link', { name: /HTTP APIs:/ }).first()).toBeVisible();
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await hiring.screenshot({
    path: '.artifacts/hiring/interview-content-library/criterion-mobile.png',
    fullPage: true,
  });
  await hiring.goto(libraryUrl);
  await expect(
    hiring.getByText('Questions', { exact: true }).filter({ visible: true }),
  ).toBeVisible();
  await expect(
    hiring.getByText('Exercises', { exact: true }).filter({ visible: true }),
  ).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/interview-content-library/counts-mobile.png',
    fullPage: true,
  });
  await hiring.setViewportSize({ width: 1280, height: 900 });
  const criterionRow = hiring.getByRole('row').filter({ hasText: 'HTTP APIs' });
  await expect(criterionRow.getByRole('cell', { name: '1', exact: true })).toBeVisible();
  await expect(criterionRow.getByRole('cell', { name: '0', exact: true })).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/interview-content-library/counts-desktop.png',
    fullPage: true,
  });
});
