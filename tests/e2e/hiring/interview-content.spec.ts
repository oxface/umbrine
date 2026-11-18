import { expectScreen } from '../readiness';
import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { hiringOrigin } from '../environment';
import { register } from '../identity';
import { fundOrganization } from '../workforce';
import type { components } from '../../../packages/api-client/src/generated/api';
type Criterion = components['schemas']['CriterionDetail'];
type ContentItem = components['schemas']['InterviewContentDetail'];

test('Interview content authors reusable questions and exercises with private durable assistance on desktop and mobile', async ({
  page,
  context,
  browser,
}) => {
  test.setTimeout(240_000);
  await mkdir('.artifacts/hiring/interview-content', { recursive: true });
  const stamp = Date.now();
  const username = `content-owner-${stamp}`;
  await page.goto('/');
  await register(page, username);
  await page.getByLabel('Organization name', { exact: true }).fill(`Content ${stamp}`);
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expect(page.getByRole('heading', { name: `Content ${stamp}`, exact: true })).toBeVisible();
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
  const libraryUrl = `${hiringOrigin}/organizations/${slug}/interview-content/all`;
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
  const publishedCriterion = (await published.json()) as Criterion;
  const revisedCriterion = await hiring.request.post(`${root}/criteria/${criterion.slug}/revise`, {
    headers,
    data: { expectedVersion: publishedCriterion.version },
  });
  expect(revisedCriterion.ok()).toBe(true);
  await hiring.getByRole('button', { name: 'New question', exact: true }).click();
  const definition = hiring.getByRole('region', { name: 'Definition', exact: true });
  await definition.getByLabel('Content name', { exact: true }).fill('My retry question');
  await definition
    .getByLabel('Candidate prompt or instructions', { exact: true })
    .fill('How do you handle duplicate client retries?');
  await definition
    .getByLabel('Background notes', { exact: true })
    .fill('Keep this reusable; no candidate-specific assumptions.');
  await definition
    .getByRole('combobox', { name: 'Add an existing criterion', exact: true })
    .fill('HTTP APIs');
  await hiring.getByRole('option', { name: 'HTTP APIs', exact: true }).click();
  // A new link prefers the working draft over an older publication, without an extra click.
  await expect(
    definition.getByRole('combobox', { name: 'Criterion revision', exact: true }),
  ).toHaveValue(/^Revision 2\b/);
  await definition.getByRole('button', { name: 'Add criterion', exact: true }).click();
  // Existing links stay explicitly pinned; select the publication for this publishable item.
  await definition.getByRole('combobox', { name: 'Criterion revision', exact: true }).click();
  await hiring.getByRole('option', { name: /Revision 1/ }).click();
  await definition.getByRole('combobox', { name: 'Add guidance for a level', exact: true }).click();
  await hiring.getByRole('option', { name: 'Advanced discussion', exact: true }).click();
  await expect(definition.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
  const itemSlug = new URL(hiring.url()).pathname.split('/').filter(Boolean).at(-1)!;
  const getItem = async () =>
    (await (
      await hiring.request.get(`${root}/interview-content/${itemSlug}`)
    ).json()) as ContentItem;
  await expect
    .poll(async () =>
      (await getItem()).draft!.content.criteria[0]?.levelGuidance.map(
        (guidance) => guidance.levelKey,
      ),
    )
    .toEqual(['strong']);
  await expect(
    hiring
      .getByRole('navigation', { name: 'Return to criterion interview content', exact: true })
      .getByRole('link', { name: '← HTTP APIs', exact: true }),
  ).toHaveAttribute('href', `/organizations/${slug}/interview-content/criteria/${criterion.slug}`);
  const assistant = hiring.getByRole('region', { name: 'Drafting assistant', exact: true });
  await expect(assistant).toBeHidden();
  await hiring
    .getByRole('group', { name: 'Authoring layout', exact: true })
    .getByRole('button', { name: 'Split view', exact: true })
    .click();
  await expect(
    assistant.getByLabel('Additional instructions (optional)', { exact: true }),
  ).toHaveValue('');
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(assistant.getByRole('button', { name: 'Apply proposal', exact: true })).toBeEnabled({
    timeout: 30_000,
  });
  await expect(
    assistant.getByRole('heading', { name: 'HTTP APIs', exact: true }).last(),
  ).toBeVisible();
  await expect(
    assistant.getByRole('heading', { name: 'Advanced discussion', exact: true }).last(),
  ).toBeVisible();
  await expect(assistant.getByRole('heading', { name: criterion.slug, exact: true })).toHaveCount(
    0,
  );
  // Generation has no adopted business effect until explicit Apply.
  expect((await getItem()).draft!.content.text.prompt).toBe(
    'How do you handle duplicate client retries?',
  );
  await hiring.reload();
  await hiring
    .getByRole('group', { name: 'Authoring layout', exact: true })
    .getByRole('button', { name: 'Split view', exact: true })
    .click();
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeEnabled();
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(definition.getByLabel('Content name', { exact: true })).toHaveValue(
    'My retry question',
  );
  await expect(
    definition.getByLabel('Candidate prompt or instructions', { exact: true }),
  ).toHaveValue(/HTTP APIs/);
  // Applied content is editable, and starting another private conversation is explicit.
  await assistant.getByRole('button', { name: 'New conversation', exact: true }).click();
  await assistant
    .getByLabel('Additional instructions (optional)', { exact: true })
    .fill('Improve the failure follow-ups; preserve my title.');
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeEnabled();
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Make failure testing more explicit.');
  await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeEnabled();
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(definition.getByLabel('Follow-up probes', { exact: true })).toHaveValue(
    'How would you test failure paths?',
  );
  await expect
    .poll(async () =>
      (await getItem()).draft!.content.criteria[0]?.levelGuidance.map(
        (guidance) => guidance.levelKey,
      ),
    )
    .toEqual(['none', 'basic', 'good', 'strong', 'expert']);
  await hiring.screenshot({
    path: '.artifacts/hiring/interview-content/editor-desktop.png',
    fullPage: true,
  });
  await hiring.setViewportSize({ width: 390, height: 844 });
  const workspace = hiring.getByRole('group', { name: 'Authoring workspace', exact: true });
  await expect(workspace.getByRole('button', { name: 'Assistant', exact: true })).toBeInViewport();
  await workspace.getByRole('button', { name: 'Assistant', exact: true }).click();
  await expect(assistant).toBeVisible();
  await assistant
    .getByLabel('Additional instructions (optional)', { exact: true })
    .fill('Unsent notes survive switching views.');
  await workspace.getByRole('button', { name: 'Definition', exact: true }).click();
  await workspace.getByRole('button', { name: 'Assistant', exact: true }).click();
  await expect(
    assistant.getByLabel('Additional instructions (optional)', { exact: true }),
  ).toHaveValue('Unsent notes survive switching views.');
  await assistant.getByLabel('Additional instructions (optional)', { exact: true }).fill('');
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await hiring.screenshot({
    path: '.artifacts/hiring/interview-content/editor-mobile.png',
    fullPage: true,
  });
  await hiring.getByRole('button', { name: 'Publish revision', exact: true }).click();
  await expect(hiring.getByText('Revision 1 published', { exact: true })).toBeVisible();
  await hiring.getByRole('tab', { name: 'Published revisions', exact: true }).click();
  await expect(hiring.getByRole('link', { name: /Revision 1/ })).toBeVisible();
  await hiring.getByRole('link', { name: /Revision 1/ }).click();
  await expectScreen(
    hiring,
    new RegExp(`/interview-content/${itemSlug}/revisions/1$`),
    hiring.getByRole('region', { name: 'Assessment criteria', exact: true }),
  );
  await expect(
    hiring
      .getByRole('region', { name: 'Assessment criteria', exact: true })
      .getByRole('link', { name: 'HTTP APIs', exact: true }),
  ).toBeVisible();
  await hiring
    .getByRole('link', { name: 'Back to current interview content', exact: true })
    .click();
  await hiring.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(
    hiring.getByText('Interview content published', { exact: true }).first(),
  ).toBeVisible();
  const csrfMissing = await hiring.request.post(`${root}/interview-content?kind=Question`);
  expect(csrfMissing.status()).toBe(400);
  await hiring.goto(libraryUrl);
  await hiring.getByRole('button', { name: 'New exercise', exact: true }).click();
  await expect(definition.getByRole('combobox', { name: 'Content kind', exact: true })).toHaveValue(
    'Practical exercise',
  );
  await hiring.goto(libraryUrl);
  await hiring.getByRole('combobox', { name: 'Content kind', exact: true }).click();
  await hiring.getByRole('option', { name: 'Question', exact: true }).click();
  await expect(hiring.getByRole('link', { name: 'My retry question', exact: true })).toBeVisible();
  await expect(hiring.getByText('Untitled interview content', { exact: true })).toHaveCount(0);
});
