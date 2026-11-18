import { expectScreen } from '../readiness';
import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { hiringOrigin } from '../environment';
import { register } from '../identity';
import { fundOrganization } from '../workforce';
import type { components } from '../../../packages/api-client/src/generated/api';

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
  await expectScreen(
    hiring,
    /\/opening-types\/opening-type-[a-f0-9]+$/,
    hiring.getByRole('region', { name: 'Definition', exact: true }),
  );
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
  const instructions = assistant.getByLabel('Instructions', { exact: true });
  const pastedNotes =
    'Revise Testing and create a missing engineering criterion.\n' +
    'Describe observable behavior and practical evidence.\n'.repeat(650) +
    'Final note: preserve the requested scope.';
  await context.grantPermissions(['clipboard-read', 'clipboard-write'], { origin: hiringOrigin });
  await hiring.evaluate((text) => navigator.clipboard.writeText(text), pastedNotes);
  await instructions.focus();
  await instructions.press('ControlOrMeta+V');
  await expect(instructions).toHaveValue(pastedNotes);
  expect(
    await instructions.evaluate((element) => ({
      scrolls: element.scrollHeight > element.clientHeight,
      height: element.clientHeight,
    })),
  ).toEqual({ scrolls: true, height: expect.any(Number) });
  expect((await instructions.boundingBox())!.height).toBeLessThanOrEqual(260);
  await hiring.screenshot({ path: '.artifacts/hiring/assistant-long-input-mobile.png' });
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(instructions).toHaveValue('');
  const typeSlug = new URL(typeUrl).pathname.split('/').at(-1)!;
  const conversation = (await (
    await hiring.request.get(`${prefix}/opening-types/${typeSlug}/conversation`)
  ).json()) as components['schemas']['OpeningTypeConversation'];
  expect(conversation.messages.find((message) => message.role === 'user')?.text).toBe(pastedNotes);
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
  const oversizedNotes = 'x'.repeat(600000);
  await instructions.fill(oversizedNotes);
  await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
  await expect(assistant.getByRole('alert')).toContainText('128K estimated-token input limit');
  await expect(instructions).toHaveValue(oversizedNotes);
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
  await expect(definition.getByRole('article')).toHaveCount(2);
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
  const beforeExtension = (await (
    await hiring.request.get(`${prefix}/opening-types/${typeSlug}`)
  ).json()) as components['schemas']['OpeningTypeDetail'];
  const pendingReference = beforeExtension.draft!.criteria.find((item) => !item.isPublished)!;
  const sharedType = (await (
    await hiring.request.post(`${prefix}/opening-types`, { headers })
  ).json()) as components['schemas']['OpeningTypeDetail'];
  expect(
    (
      await hiring.request.put(`${prefix}/opening-types/${sharedType.slug}/draft`, {
        headers,
        data: {
          expectedVersion: sharedType.version,
          content: {
            name: 'Another opening type',
            description: 'Shared draft scope',
            backgroundNotes: '',
            criteria: [
              {
                criterionSlug: pendingReference.criterionSlug,
                revision: pendingReference.revision,
              },
            ],
          },
        },
      })
    ).ok(),
  ).toBe(true);
  await instructions.fill('Extend existing criteria with additional source detail; reuse only.');
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(proposal.getByText('Extend existing criterion', { exact: true })).toHaveCount(2);
  const extension = proposal.getByRole('listitem').filter({ hasText: 'Engineering practice' });
  await expect(extension.getByRole('note')).toContainText('1 other Opening type.');
  await extension.getByRole('button', { name: 'Preview rubric', exact: true }).click();
  await expect(extension.getByRole('region', { name: 'Before', exact: true })).toBeVisible();
  await expect(
    extension.getByRole('region', { name: 'After applying', exact: true }),
  ).toContainText('Additional source detail.');
  await hiring.screenshot({
    path: '.artifacts/hiring/extend-pending-preview-mobile.png',
    fullPage: true,
  });
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(proposal).toHaveCount(0);
  const updatedCriteria = (await (
    await hiring.request.get(`${prefix}/criteria`)
  ).json()) as components['schemas']['PagedResultOfCriterionSummary'];
  const pendingCriterion = updatedCriteria.items.find((x) => x.name === 'Engineering practice')!;
  const updatedDraft = (await (
    await hiring.request.get(`${prefix}/criteria/${pendingCriterion.slug}`)
  ).json()) as components['schemas']['CriterionDetail'];
  expect(updatedDraft.draft!.content.description).toContain('Additional source detail.');
  expect(updatedDraft.draft!.number).toBe(1);
  await hiring.setViewportSize({ width: 1440, height: 1000 });
  await expect(definition).toBeVisible();
  await expect(assistant).toBeHidden();
  await hiring
    .getByRole('group', { name: 'Authoring layout', exact: true })
    .getByRole('button', { name: 'Split view', exact: true })
    .click();
  await expect(assistant).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/opening-type-assistant-desktop.png',
    fullPage: true,
  });
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await hiring.goto(typeUrl);
  await expect(
    definition.getByRole('table', { name: 'Assessment scope', exact: true }).getByRole('row'),
  ).toHaveCount(3);
});
