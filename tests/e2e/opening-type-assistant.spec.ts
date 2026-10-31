import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { hiringOrigin } from './environment';
import { register } from './identity';
import { fundOrganization } from './workforce';
import type { components } from '../../packages/api-client/src/generated/api';

test('Opening type assistant refines catalogue choices and continues after atomic apply on mobile', async ({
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
  await expect(hiring).toHaveURL(`${hiringOrigin}/organizations/${slug}/criteria`);
  await fundOrganization(browser, slug);
  const session = (await (await hiring.request.get(`${hiringOrigin}/api/session`)).json()) as {
    csrfToken: string;
  };
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const prefix = `${hiringOrigin}/api/organizations/${slug}/hiring`;
  const created = (await (
    await hiring.request.post(`${prefix}/criteria`, { headers })
  ).json()) as components['schemas']['CriterionDetail'];
  const saved = (await (
    await hiring.request.put(`${prefix}/criteria/${created.slug}/draft`, {
      headers,
      data: {
        expectedVersion: created.version,
        context: 'Original criterion notes',
        content: {
          name: 'Testing',
          description: 'Test software behavior.',
          levels: created.draft!.content.levels.map((x) => ({
            ...x,
            description: `Evidence for ${x.label}`,
          })),
        },
      },
    })
  ).json()) as components['schemas']['CriterionDetail'];
  expect(
    (
      await hiring.request.post(`${prefix}/criteria/${created.slug}/publish`, {
        headers,
        data: { expectedVersion: saved.version },
      })
    ).ok(),
  ).toBe(true);
  await hiring.goto(`${hiringOrigin}/organizations/${slug}/opening-types`);
  await hiring.getByRole('button', { name: 'New opening type', exact: true }).click();
  await expect(hiring).toHaveURL(/\/opening-types\/opening-type-[a-f0-9]+$/);
  const typeUrl = hiring.url();
  const definition = hiring.getByRole('region', { name: 'Definition', exact: true });
  await definition.getByLabel('Opening type name', { exact: true }).fill('Backend');
  await definition
    .getByLabel('Background notes', { exact: true })
    .fill('Keep these saved notes unchanged.');
  await expect(definition.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
  await hiring.setViewportSize({ width: 390, height: 844 });
  await hiring.getByRole('button', { name: 'Assistant', exact: true }).click();
  await expect(definition).toBeHidden();
  const assistant = hiring.getByRole('region', { name: 'Drafting assistant', exact: true });
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Revise Testing and create a missing engineering criterion.');
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  const proposal = assistant.getByLabel('Proposed changes', { exact: true });
  await expect(proposal.getByText('Revise published criterion', { exact: true })).toBeVisible();
  await expect(proposal.getByText('Create criterion draft', { exact: true })).toBeVisible();
  const newCriterion = proposal.getByRole('listitem').filter({ hasText: 'Create criterion draft' });
  await newCriterion.getByRole('button', { name: 'Preview rubric', exact: true }).click();
  await expect(
    newCriterion.getByText('Observable behavior at Expert', { exact: true }),
  ).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/opening-type-assistant-mobile-proposal.png',
    fullPage: true,
  });
  await newCriterion.getByRole('button', { name: 'Preview rubric', exact: true }).click();
  expect(
    ((await (await hiring.request.get(`${prefix}/criteria`)).json()) as { totalCount: number })
      .totalCount,
  ).toBe(1);
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Reuse existing unchanged; mention error handling in description.');
  await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
  await expect(proposal.getByText('Reuse', { exact: true })).toBeVisible();
  await expect(proposal.getByText('Revise published criterion', { exact: true })).toHaveCount(0);
  await hiring.reload();
  await hiring.getByRole('button', { name: 'Assistant', exact: true }).click();
  await expect(proposal.getByText('Reuse', { exact: true })).toBeVisible();
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(assistant.getByText('Proposal applied to the draft', { exact: true })).toBeVisible();
  await hiring.getByRole('button', { name: 'Definition', exact: true }).click();
  await expect(definition.getByLabel('Description', { exact: true })).toHaveValue(/error handling/);
  await expect(definition.getByLabel('Background notes', { exact: true })).toHaveValue(
    'Keep these saved notes unchanged.',
  );
  await expect(definition.getByRole('listitem')).toHaveCount(2);
  await hiring.screenshot({
    path: '.artifacts/hiring/opening-type-assistant-mobile-definition.png',
    fullPage: true,
  });
  await hiring.getByRole('button', { name: 'Assistant', exact: true }).click();
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Keep all existing identities; reuse only and refine description.');
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(proposal.getByText('Reuse', { exact: true })).toHaveCount(2);
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(proposal).toHaveCount(0);
  expect(
    ((await (await hiring.request.get(`${prefix}/criteria`)).json()) as { totalCount: number })
      .totalCount,
  ).toBe(2);
  await hiring.setViewportSize({ width: 1440, height: 1000 });
  await expect(definition).toBeVisible();
  await expect(assistant).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/opening-type-assistant-desktop.png',
    fullPage: true,
  });
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await hiring.goto(typeUrl);
  await expect(definition.getByRole('listitem')).toHaveCount(2);
});
