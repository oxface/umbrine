import { expectScreen, openPopup } from '../readiness';
import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { hiringOrigin } from '../environment';
import { register } from '../identity';
import type { components } from '../../../packages/api-client/src/generated/api';

test('Opening types share criterion revisions, enforce publication, retain history and support mobile authoring', async ({
  page,
  context,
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
  await role
    .getByRole('checkbox', {
      name: 'Maintain Hiring opening types (includes publishing)',
      exact: true,
    })
    .check();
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
  };
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const criteriaPrefix = `${hiringOrigin}/api/organizations/${slug}/hiring/criteria`;
  async function criterion(name: string, publish: boolean) {
    const created = (await (
      await hiring.request.post(criteriaPrefix, { headers })
    ).json()) as components['schemas']['CriterionDetail'];
    const savedResponse = await hiring.request.put(`${criteriaPrefix}/${created.slug}/draft`, {
      headers,
      data: {
        expectedVersion: created.version,
        context: '',
        content: {
          name,
          description: 'Observable assessment behavior.',
          levels: created.draft!.content.levels.map((level) => ({
            ...level,
            description: `Evidence for ${level.label}.`,
          })),
        },
      },
    });
    expect(savedResponse.ok()).toBe(true);
    const saved = (await savedResponse.json()) as components['schemas']['CriterionDetail'];
    if (publish) {
      const response = await hiring.request.post(`${criteriaPrefix}/${saved.slug}/publish`, {
        headers,
        data: { expectedVersion: saved.version },
      });
      expect(response.ok()).toBe(true);
    }
    return saved;
  }
  const http = await criterion('HTTP design', false);
  await criterion('Architecture', true);
  await openPopup(
    hiring.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
    hiring.getByRole('dialog'),
  );
  await hiring.getByRole('link', { name: 'Opening types', exact: true }).click();
  await openPopup(
    hiring.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
    hiring.getByRole('dialog'),
  );
  const navigation = hiring.getByRole('navigation', { name: 'Hiring', exact: true });
  await expect(
    navigation.getByRole('link', { name: 'Opening types', exact: true }),
  ).toHaveAttribute('aria-current', 'page');
  await expect(
    navigation.getByRole('link', { name: 'Assessment criteria', exact: true }),
  ).not.toHaveAttribute('aria-current', 'page');
  await navigation.getByRole('link', { name: 'Opening types', exact: true }).click();
  await hiring.getByRole('button', { name: 'New opening type', exact: true }).click();
  await expectScreen(
    hiring,
    /\/opening-types\/opening-type-[a-f0-9]+$/,
    hiring.getByRole('region', { name: 'Definition', exact: true }),
  );
  const typeUrl = hiring.url();
  const definition = hiring.getByRole('region', { name: 'Definition', exact: true });
  const saved = definition.getByRole('status').filter({ hasText: 'Draft saved' });
  await definition.getByLabel('Opening type name', { exact: true }).fill('.NET Developer');
  await definition
    .getByLabel('Description', { exact: true })
    .fill('Reusable backend assessment scope.');
  await definition
    .getByLabel('Background notes', { exact: true })
    .fill('Focus on backend responsibilities.');
  await expect(saved).toBeVisible();
  const scope = definition.getByRole('region', { name: 'Assessment scope', exact: true });
  const pickerPanel = hiring.getByRole('dialog', {
    name: 'Add an existing criterion',
    exact: true,
  });
  async function openPicker() {
    await definition
      .getByRole('button', { name: 'Add an existing criterion', exact: true })
      .click();
  }
  async function closeDetail(name: string) {
    await hiring
      .getByRole('dialog', { name, exact: true })
      .getByRole('button', { name: 'Close', exact: true })
      .click();
  }
  async function add(name: string, draft: boolean) {
    await openPicker();
    await pickerPanel
      .getByRole('combobox', { name: 'Add an existing criterion', exact: true })
      .fill(name);
    await hiring.getByRole('option', { name, exact: true }).click();
    await pickerPanel.getByRole('combobox', { name: 'Criterion revision', exact: true }).click();
    const revision = hiring.getByRole('option', { name: /^Revision 1 ·/ });
    await expect(revision).toContainText(draft ? 'Draft' : 'Published');
    await expect(revision).toContainText(draft ? 'Updated' : 'Published');
    await revision.click();
    await pickerPanel.getByRole('button', { name: 'Add criterion', exact: true }).click();
    await closeDetail(name);
    await expect(saved).toBeVisible();
  }
  await add('HTTP design', true);
  await add('Architecture', false);
  await expect(scope.getByRole('table').getByRole('row')).toHaveCount(3);
  await openPicker();
  const picker = pickerPanel.getByRole('combobox', {
    name: 'Add an existing criterion',
    exact: true,
  });
  await picker.click();
  await expect(
    hiring.getByText('All matching criteria are already included in this opening type.', {
      exact: true,
    }),
  ).toBeVisible();
  await hiring.getByRole('combobox', { name: 'Add an existing criterion', exact: true }).click();
  await hiring
    .getByRole('combobox', { name: 'Add an existing criterion', exact: true })
    .press('Escape');
  await pickerPanel.getByRole('button', { name: 'Close', exact: true }).click();
  const draftUrl = `${hiringOrigin}/organizations/${slug}/criteria/${http.slug}`;
  await scope.getByRole('button', { name: 'HTTP design', exact: true }).click();
  const draftLink = hiring
    .getByRole('dialog', { name: 'HTTP design', exact: true })
    .getByRole('link', { name: 'HTTP design', exact: true });
  await expect(draftLink).toHaveAttribute('href', new URL(draftUrl).pathname);
  await draftLink.click();
  await expectScreen(
    hiring,
    draftUrl,
    hiring.getByRole('button', { name: 'Publish revision', exact: true }),
  );
  await expect(hiring.getByRole('button', { name: 'Publish revision', exact: true })).toBeVisible();
  await hiring.goto(`${draftUrl}/revisions/1`);
  await expectScreen(
    hiring,
    draftUrl,
    hiring.getByRole('button', { name: 'Publish revision', exact: true }),
  );
  await hiring.goto(typeUrl);
  for (let index = 0; index < 24; index++)
    await criterion(`ZZ criterion ${String(index).padStart(2, '0')}`, false);
  await hiring.reload();
  await openPicker();
  await picker.click();
  await expect(hiring.getByRole('option', { name: 'ZZ criterion 23', exact: true })).toHaveCount(0);
  await hiring.getByRole('button', { name: 'Load more criteria', exact: true }).click();
  await expect(hiring.getByRole('option', { name: 'ZZ criterion 23', exact: true })).toBeVisible();
  await expect(hiring.getByRole('option', { name: 'HTTP design', exact: true })).toHaveCount(0);
  await hiring.getByRole('combobox', { name: 'Add an existing criterion', exact: true }).click();
  await hiring
    .getByRole('combobox', { name: 'Add an existing criterion', exact: true })
    .press('Escape');
  await pickerPanel.getByRole('button', { name: 'Close', exact: true }).click();
  await scope.getByRole('button', { name: 'Architecture', exact: true }).click();
  const architecture = hiring.getByRole('dialog', { name: 'Architecture', exact: true });
  await expect(
    architecture.getByRole('link', { name: 'Architecture', exact: true }),
  ).toHaveAttribute('href', /\/revisions\/1$/);
  await architecture.getByRole('button', { name: 'Move Architecture up', exact: true }).click();
  await closeDetail('Architecture');
  await expect(scope.getByRole('table').getByRole('row').nth(1)).toContainText('Architecture');
  await expect(saved).toBeVisible();
  await scope.getByRole('button', { name: 'Architecture', exact: true }).click();
  const pageScroll = await hiring.evaluate(() => window.scrollY);
  await architecture
    .getByRole('combobox', { name: 'Change revision for Architecture', exact: true })
    .click();
  await expect(hiring.getByRole('listbox')).toBeVisible();
  expect(await hiring.evaluate(() => window.scrollY)).toBe(pageScroll);
  await architecture
    .getByRole('combobox', { name: 'Change revision for Architecture', exact: true })
    .press('Escape');
  await expect(architecture).toHaveCSS('position', 'fixed');
  await architecture.getByRole('button', { name: 'Preview rubric', exact: true }).click();
  await expect(architecture.getByText('Evidence for Expert.', { exact: true })).toBeVisible();
  await closeDetail('Architecture');
  await hiring.getByRole('button', { name: 'Publish revision', exact: true }).click();
  await expect(hiring.getByRole('alert')).toContainText('Publish all selected criterion revisions');
  await expect(hiring.getByRole('complementary')).toContainText('HTTP design');
  await hiring.setViewportSize({ width: 390, height: 844 });
  await hiring.screenshot({ path: '.artifacts/hiring/opening-type-mobile.png', fullPage: true });
  expect(
    await hiring.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth),
  ).toBe(true);
  await scope.getByRole('button', { name: 'Architecture', exact: true }).click();
  await architecture.getByRole('button', { name: 'Remove Architecture', exact: true }).click();
  await expect(scope.getByRole('article')).toHaveCount(1);
  await expect(saved).toBeVisible();
  await add('Architecture', false);
  await hiring.setViewportSize({ width: 1280, height: 900 });

  // An external maintainer's write must not be overwritten by a stale editor.
  const typeApi = typeUrl
    .replace('/organizations/', '/api/organizations/')
    .replace('/opening-types/', '/hiring/opening-types/');
  const currentResponse = await hiring.request.get(typeApi);
  expect(currentResponse.ok()).toBe(true);
  const current = (await currentResponse.json()) as components['schemas']['OpeningTypeDetail'];
  const changed = await hiring.request.put(`${typeApi}/draft`, {
    headers,
    data: {
      content: { ...current.draft!.content, description: 'Another maintainer saved this.' },
      expectedVersion: current.version,
    },
  });
  expect(changed.ok()).toBe(true);
  await definition.getByLabel('Description', { exact: true }).fill('Stale local edits');
  await expect(hiring.getByRole('alert')).toContainText('This record changed');
  await hiring.getByRole('button', { name: 'Reload saved version', exact: true }).click();
  await hiring
    .getByRole('alertdialog')
    .getByRole('button', { name: 'Reload saved version', exact: true })
    .click();
  await expect(definition.getByLabel('Description', { exact: true })).toHaveValue(
    'Another maintainer saved this.',
  );
  const publication = await hiring.request.post(`${criteriaPrefix}/${http.slug}/publish`, {
    headers,
    data: { expectedVersion: http.version },
  });
  expect(publication.ok()).toBe(true);
  await hiring.getByRole('button', { name: 'Publish revision', exact: true }).click();
  await expect(hiring.getByText('Revision 1 published', { exact: true })).toBeVisible();
  await expect(definition.getByRole('status')).toHaveCount(0);
  await hiring.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(hiring.getByText('Revision published', { exact: true })).toBeVisible();
  await hiring.getByRole('tab', { name: 'Published revisions', exact: true }).click();
  const revisions = hiring.getByRole('table', { name: 'Published revisions', exact: true });
  await expect(revisions.locator('time')).toHaveCount(1);
  await revisions.getByRole('row').nth(1).getByRole('cell').nth(1).click();
  await expectScreen(
    hiring,
    `${typeUrl}/revisions/1`,
    hiring.getByRole('heading', { name: '.NET Developer', exact: true }),
  );
  await hiring.reload();
  await expect(hiring.getByRole('heading', { name: '.NET Developer', exact: true })).toBeVisible();
  await hiring.getByRole('link', { name: 'Back to current opening type', exact: true }).click();
  await hiring.getByRole('button', { name: 'Start new revision', exact: true }).click();
  await expect(hiring.getByText('Editing revision 2', { exact: true })).toBeVisible();
  await expect(
    definition.getByRole('table', { name: 'Assessment scope', exact: true }).getByRole('row'),
  ).toHaveCount(3);
  await definition.getByLabel('Opening type name', { exact: true }).fill('.NET Developer v2');
  await expect(saved).toBeVisible();
  await hiring.screenshot({ path: '.artifacts/hiring/opening-type-desktop.png', fullPage: true });
  await hiring.getByRole('link', { name: '← Opening types', exact: true }).click();
  await hiring.getByLabel('Search opening types', { exact: true }).fill('.NET Developer v2');
  await hiring
    .getByRole('table', { name: 'Opening types', exact: true })
    .getByRole('row')
    .nth(1)
    .getByRole('cell')
    .nth(1)
    .click();
  await expectScreen(
    hiring,
    typeUrl,
    hiring.getByRole('region', { name: 'Definition', exact: true }),
  );

  // A second independently authored type reuses the same revision, not a copied rubric.
  await hiring.getByRole('link', { name: '← Opening types', exact: true }).click();
  await hiring.getByRole('button', { name: 'New opening type', exact: true }).click();
  await definition.getByLabel('Opening type name', { exact: true }).fill('Fullstack');
  await definition.getByLabel('Description', { exact: true }).fill('Shared HTTP assessment.');
  await add('HTTP design', false);
  await hiring.getByRole('button', { name: 'Publish revision', exact: true }).click();
  await expect(hiring.getByText('Revision 1 published', { exact: true })).toBeVisible();
});
