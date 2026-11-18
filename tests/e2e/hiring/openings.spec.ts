import { expectScreen } from '../readiness';
import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { hiringOrigin } from '../environment';
import { register } from '../identity';
import { fundOrganization } from '../workforce';
import type { components } from '../../../packages/api-client/src/generated/api';

test('Opening preparation tailors selected revisions and applies private assistance on mobile', async ({
  page,
  context,
  browser,
}) => {
  test.setTimeout(300_000);
  await mkdir('.artifacts/hiring', { recursive: true });
  const stamp = Date.now();
  const username = `opening-owner-${stamp}`;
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
  await role.getByRole('checkbox', { name: 'Maintain Hiring openings', exact: true }).check();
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
  await fundOrganization(browser, slug);
  const session = (await (await hiring.request.get(`${hiringOrigin}/api/session`)).json()) as {
    csrfToken: string;
  };
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const prefix = `${hiringOrigin}/api/organizations/${slug}/hiring`;
  const createCriterion = async (name: string) => {
    const created = (await (
      await hiring.request.post(`${prefix}/criteria`, { headers })
    ).json()) as components['schemas']['CriterionDetail'];
    return (await (
      await hiring.request.put(`${prefix}/criteria/${created.slug}/draft`, {
        headers,
        data: {
          expectedVersion: created.version,
          context: 'Library context',
          content: {
            ...created.draft!.content,
            name,
            description: 'Reusable assessment scope',
            levels: created.draft!.content.levels.map((level) => ({
              ...level,
              description: `Evidence for ${level.label}`,
            })),
          },
        },
      })
    ).json()) as components['schemas']['CriterionDetail'];
  };
  let testing = await createCriterion('Testing');
  for (const operation of ['publish', 'revise', 'publish']) {
    const response = await hiring.request.post(`${prefix}/criteria/${testing.slug}/${operation}`, {
      headers,
      data: { expectedVersion: testing.version },
    });
    expect(response.ok()).toBe(true);
    testing = (await response.json()) as components['schemas']['CriterionDetail'];
  }
  const cloud = await createCriterion('Cloud');
  const english = await createCriterion('English');
  const createdType = (await (
    await hiring.request.post(`${prefix}/opening-types`, { headers })
  ).json()) as components['schemas']['OpeningTypeDetail'];
  expect(
    (
      await hiring.request.put(`${prefix}/opening-types/${createdType.slug}/draft`, {
        headers,
        data: {
          expectedVersion: createdType.version,
          content: {
            name: 'Backend type',
            description: 'Reusable scope',
            backgroundNotes: '',
            criteria: [testing, cloud].map((item) => ({ criterionSlug: item.slug, revision: 1 })),
          },
        },
      })
    ).ok(),
  ).toBe(true);
  await hiring.goto(`${hiringOrigin}/organizations/${slug}/openings`);
  await hiring.getByRole('button', { name: 'New opening', exact: true }).click();
  await expectScreen(
    hiring,
    /\/openings\/opening-[a-f0-9]+$/,
    hiring.getByRole('region', { name: 'Definition', exact: true }),
  );
  const openingSlug = new URL(hiring.url()).pathname.split('/').at(-1)!;
  const definition = hiring.getByRole('region', { name: 'Definition', exact: true });
  for (const label of ['Opening name', 'Description', 'Background notes']) {
    await expect(definition.getByLabel(label, { exact: true })).toHaveCSS('font-weight', '400');
  }
  await definition.getByLabel('Opening code', { exact: true }).fill('EG4090');
  await definition.getByLabel('Opening name', { exact: true }).fill('Backend engineer');
  await definition.getByLabel('Description', { exact: true }).fill('Human project description');
  await definition.getByLabel('Background notes', { exact: true }).fill('Keep this saved context');
  await expect
    .poll(
      async () =>
        (
          (await (
            await hiring.request.get(`${prefix}/openings/${openingSlug}`)
          ).json()) as components['schemas']['OpeningDetail']
        ).draft.backgroundNotes,
    )
    .toBe('Keep this saved context');
  await definition
    .getByRole('combobox', { name: 'Find an opening type', exact: true })
    .fill('Backend');
  await hiring.getByRole('option', { name: 'Backend type', exact: true }).click();
  await definition.getByRole('button', { name: 'Use selected revision', exact: true }).click();
  await expect(
    definition.getByRole('combobox', { name: 'Find an opening type', exact: true }),
  ).toHaveCount(0);
  await definition.getByRole('button', { name: 'Change opening type', exact: true }).click();
  await expect(
    definition.getByRole('combobox', { name: 'Find an opening type', exact: true }),
  ).toBeVisible();
  await definition.getByRole('button', { name: 'Cancel type change', exact: true }).click();
  await expect(
    definition.getByRole('combobox', { name: 'Find an opening type', exact: true }),
  ).toHaveCount(0);
  await definition.getByRole('button', { name: 'Testing', exact: true }).click();
  const testingSection = hiring.getByRole('dialog', { name: 'Testing', exact: true });
  await expect(testingSection).toBeVisible();
  await expect(testingSection.getByLabel('Assessment notes', { exact: true })).toHaveCSS(
    'font-weight',
    '400',
  );
  await expect(testingSection).toContainText('This criterion has a newer published revision (2).');
  const revisionPicker = testingSection.getByRole('combobox', {
    name: 'Change revision for Testing',
    exact: true,
  });
  await revisionPicker.click();
  await hiring.getByRole('option', { name: /Revision 2.*Published/ }).click();
  await expect(
    testingSection.getByRole('button', { name: 'Use Opening type revision', exact: true }),
  ).toBeVisible();
  await expect
    .poll(async () => {
      const saved = (await (
        await hiring.request.get(`${prefix}/openings/${openingSlug}`)
      ).json()) as components['schemas']['OpeningDetail'];
      return saved.source.criteria.find((item) => item.criterionSlug === testing.slug)?.revision;
    })
    .toBe(2);
  await testingSection
    .getByRole('button', { name: 'Use Opening type revision', exact: true })
    .click();
  await expect(testingSection).toContainText('This criterion has a newer published revision (2).');
  await expect
    .poll(async () => {
      const saved = (await (
        await hiring.request.get(`${prefix}/openings/${openingSlug}`)
      ).json()) as components['schemas']['OpeningDetail'];
      return saved.source.criteria.find((item) => item.criterionSlug === testing.slug)?.revision;
    })
    .toBe(1);
  await revisionPicker.click();
  await hiring.getByRole('option', { name: /Revision 2.*Published/ }).click();
  await testingSection.getByRole('combobox', { name: 'Target level', exact: true }).click();
  await hiring.getByRole('option', { name: 'Strong', exact: true }).click();
  await testingSection.getByRole('combobox', { name: 'Priority', exact: true }).click();
  await hiring.getByRole('option', { name: 'High', exact: true }).click();
  await testingSection
    .getByLabel('Assessment notes', { exact: true })
    .fill('Boundary tests matter');
  await testingSection.getByRole('button', { name: 'Close', exact: true }).click();
  await definition.getByRole('button', { name: 'Cloud', exact: true }).click();
  const cloudDetails = hiring.getByRole('dialog', { name: 'Cloud', exact: true });
  await cloudDetails
    .getByRole('checkbox', { name: 'Include in assessment', exact: true })
    .uncheck();
  await cloudDetails.getByRole('button', { name: 'Close', exact: true }).click();
  await definition.getByRole('button', { name: 'Add an existing criterion', exact: true }).click();
  const addition = hiring.getByRole('dialog', { name: 'Add an existing criterion', exact: true });
  await addition
    .getByRole('combobox', { name: 'Add an existing criterion', exact: true })
    .fill('English');
  await hiring.getByRole('option', { name: 'English', exact: true }).click();
  await addition.getByRole('combobox', { name: 'Criterion revision', exact: true }).click();
  await hiring.getByRole('option', { name: /Revision 1/ }).click();
  await addition.getByRole('button', { name: 'Add criterion', exact: true }).click();
  await expect(definition.getByRole('button', { name: 'English', exact: true })).toBeVisible();
  await expect(definition.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/opening-definition-desktop.png',
    fullPage: true,
  });
  await hiring.setViewportSize({ width: 390, height: 844 });
  await expect(definition.getByLabel('Description', { exact: true })).toHaveCSS(
    'font-weight',
    '400',
  );
  await hiring.screenshot({
    path: '.artifacts/hiring/opening-definition-mobile.png',
    fullPage: true,
  });
  await hiring.getByRole('button', { name: 'Assistant', exact: true }).click();
  const assistant = hiring.getByRole('region', { name: 'Drafting assistant', exact: true });
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Set Strong targets and High priority. Preserve the excluded cloud criterion and notes.');
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  const proposal = assistant.getByLabel('Proposed changes', { exact: true });
  await expect(proposal.getByText('Excluded from assessment', { exact: true })).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/opening-proposal-mobile.png',
    fullPage: true,
  });
  const before = (await (
    await hiring.request.get(`${prefix}/openings/${openingSlug}`)
  ).json()) as components['schemas']['OpeningDetail'];
  expect(before.draft.description).toBe('Human project description');
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Set Strong targets and High priority; preserve the excluded cloud criterion.');
  await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(proposal).toHaveCount(0);
  const after = (await (
    await hiring.request.get(`${prefix}/openings/${openingSlug}`)
  ).json()) as components['schemas']['OpeningDetail'];
  expect(after.draft.backgroundNotes).toBe('Keep this saved context');
  expect(after.draft.code).toBe('EG4090');
  expect(after.slug).toBe('eg4090');
  expect(
    after.draft.requirements.find((item) => item.criterionSlug === testing.slug),
  ).toMatchObject({
    targetLevelKey: 'strong',
    priority: 'High',
    assessmentNotes: 'Boundary tests matter',
    revisionOverride: 2,
  });
  expect(
    after.draft.requirements.find((item) => item.criterionSlug === cloud.slug)?.isExcluded,
  ).toBe(true);
  expect(after.draft.additionalCriteria).toEqual([{ criterionSlug: english.slug, revision: 1 }]);
  for (const source of [testing, cloud, english])
    expect(
      (
        (await (
          await hiring.request.get(`${prefix}/criteria/${source.slug}`)
        ).json()) as components['schemas']['CriterionDetail']
      ).version,
    ).toBe(source.version);
  await hiring.setViewportSize({ width: 1440, height: 1000 });
  await hiring.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(
    hiring.getByText('Assisted proposal applied', { exact: true }).first(),
  ).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/opening-history-desktop.png',
    fullPage: true,
  });
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await hiring.goto(`${hiringOrigin}/organizations/${slug}/openings`);
  await hiring.getByLabel('Search openings by name or code', { exact: true }).fill('EG4090');
  await hiring.getByRole('row', { name: /EG4090.*Backend engineer/ }).click();
  await expectScreen(
    hiring,
    `${hiringOrigin}/organizations/${slug}/openings/eg4090`,
    hiring.getByLabel('Opening code', { exact: true }),
  );
  await expect(hiring.getByLabel('Opening code', { exact: true })).toHaveValue('EG4090');
  expect((await hiring.request.get(`${prefix}/openings/eg4090/blueprint`)).ok()).toBe(true);
  await hiring.getByLabel('Opening code', { exact: true }).fill('EG4091');
  await expect
    .poll(
      async () =>
        (
          (await (
            await hiring.request.get(`${prefix}/openings/eg4090`)
          ).json()) as components['schemas']['OpeningDetail']
        ).slug,
    )
    .toBe('eg4091');
  await hiring.reload();
  await expect(hiring.getByLabel('Opening code', { exact: true })).toHaveValue('EG4091');
  const clearedCode = hiring.waitForResponse(
    (response) =>
      response.request().method() === 'PUT' &&
      response.url().endsWith('/openings/eg4090/draft') &&
      response.request().postDataJSON().content.code === '',
    { timeout: 30_000 },
  );
  await hiring.getByLabel('Opening code', { exact: true }).fill('');
  expect((await clearedCode).ok()).toBe(true);
  await expect
    .poll(
      async () =>
        (
          (await (
            await hiring.request.get(`${prefix}/openings/eg4090`)
          ).json()) as components['schemas']['OpeningDetail']
        ).slug,
    )
    .toBe(openingSlug);
  await hiring.reload();
  await expect(hiring.getByLabel('Opening code', { exact: true })).toHaveValue('');

  // Infer a type and missing coverage from an unlinked Opening; decisions stay reviewable.
  await createCriterion('AI-augmented development');
  await hiring.goto(`${hiringOrigin}/organizations/${slug}/openings`);
  await hiring.getByRole('button', { name: 'New opening', exact: true }).click();
  await expectScreen(
    hiring,
    /\/openings\/opening-[a-f0-9]+$/,
    hiring.getByRole('region', { name: 'Definition', exact: true }),
  );
  const inferredSlug = new URL(hiring.url()).pathname.split('/').at(-1)!;
  await hiring.getByLabel('Opening name', { exact: true }).fill('AI solutions engineer');
  await hiring
    .getByLabel('Description', { exact: true })
    .fill('Develop and evaluate AI-powered solutions, beyond using AI coding tools.');
  await expect(hiring.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
  await hiring.setViewportSize({ width: 390, height: 844 });
  await hiring.getByRole('button', { name: 'Assistant', exact: true }).click();
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('infer scope and cover AI Engineering');
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(
    proposal.getByRole('region', { name: 'Proposed assessment scope', exact: true }),
  ).toContainText('Backend type');
  await expect(proposal.getByText('AI Engineering', { exact: true })).toBeVisible();
  await expect(proposal.getByText('Create criterion draft', { exact: true })).toBeVisible();
  const pending = (await (
    await hiring.request.get(`${prefix}/openings/${inferredSlug}`)
  ).json()) as components['schemas']['OpeningDetail'];
  expect(pending.draft.openingType).toBeNull();
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('infer scope; reuse English instead');
  await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
  await expect(proposal.getByText('AI Engineering', { exact: true })).toHaveCount(0);
  await expect(proposal.getByText('English', { exact: true })).toBeVisible();
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('infer scope and cover AI Engineering');
  await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
  await expect(proposal.getByText('AI Engineering', { exact: true })).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/opening-inferred-scope-mobile.png',
    fullPage: true,
  });
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(proposal).toHaveCount(0);
  const inferred = (await (
    await hiring.request.get(`${prefix}/openings/${inferredSlug}`)
  ).json()) as components['schemas']['OpeningDetail'];
  expect(inferred.draft.openingType).toEqual({ slug: createdType.slug, revision: 1 });
  expect(inferred.draft.additionalCriteria).toHaveLength(1);
  const ai = (await (
    await hiring.request.get(
      `${prefix}/criteria/${inferred.draft.additionalCriteria[0].criterionSlug}`,
    )
  ).json()) as components['schemas']['CriterionDetail'];
  expect(ai.draft?.content.name).toBe('AI Engineering');
  expect(ai.published).toBeNull();
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('infer scope; retain the existing AI Engineering criterion');
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(proposal.getByText('Reuse', { exact: true })).toBeVisible();
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(proposal).toHaveCount(0);
  const reapplied = (await (
    await hiring.request.get(`${prefix}/openings/${inferredSlug}`)
  ).json()) as components['schemas']['OpeningDetail'];
  expect(reapplied.draft.additionalCriteria).toEqual(inferred.draft.additionalCriteria);
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await hiring.getByRole('button', { name: 'Definition', exact: true }).click();
  await hiring.getByRole('button', { name: 'AI Engineering', exact: true }).click();
  await hiring
    .getByRole('dialog', { name: 'AI Engineering', exact: true })
    .getByRole('link', { name: 'AI Engineering', exact: true })
    .click();
  await expectScreen(
    hiring,
    `${hiringOrigin}/organizations/${slug}/criteria/${ai.slug}`,
    hiring.getByLabel('Criterion name', { exact: true }),
  );
  await expect(hiring.getByLabel('Criterion name', { exact: true })).toHaveValue('AI Engineering');
});
