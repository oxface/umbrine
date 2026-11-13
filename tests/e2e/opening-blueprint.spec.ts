import { expect, test } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import { hiringOrigin } from './environment';
import { register } from './identity';
import { fundOrganization } from './workforce';
import type { components } from '../../packages/api-client/src/generated/api';
type Opening = components['schemas']['OpeningDetail'];
type Blueprint = components['schemas']['OpeningBlueprintDetail'];
type Criterion = components['schemas']['CriterionDetail'];
type Conversation = components['schemas']['OpeningBlueprintConversation'];
test.use({ actionTimeout: 15000 });
test('Opening interview blueprint supports manual budgets, native refinement and explicit Apply on desktop and mobile', async ({
  page,
  context,
  browser,
}) => {
  test.setTimeout(240000);
  await mkdir('.artifacts/hiring/blueprints', { recursive: true });
  const stamp = Date.now();
  const username = `blueprint-owner-${stamp}`;
  await page.goto('/');
  await register(page, username);
  await page.getByLabel('Organization name', { exact: true }).fill(`Blueprint ${stamp}`);
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: `Blueprint ${stamp}`, exact: true }),
  ).toBeVisible();
  const slug = new URL(page.url()).pathname.split('/').at(-1)!;
  await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
  await page.getByRole('button', { name: 'New role', exact: true }).click();
  const role = page.getByRole('dialog', { name: 'New role', exact: true });
  await role.getByLabel('Role name', { exact: true }).fill('Blueprint author');
  for (const permission of [
    'Maintain Hiring criteria (includes publishing)',
    'View Hiring opening types',
    'Maintain Hiring openings',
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
  await hiring.goto(`${hiringOrigin}/organizations/${slug}/openings`);
  await expect(hiring.getByRole('heading', { name: 'Openings', exact: true })).toBeVisible();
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
          ...criterion.draft!.content,
          name: 'Backend engineering',
          description: 'Design reliable APIs.',
        },
      },
    })
  ).json()) as Criterion;
  let opening = (await (
    await hiring.request.post(`${root}/openings`, { headers })
  ).json()) as Opening;
  opening = (await (
    await hiring.request.put(`${root}/openings/${opening.slug}/draft`, {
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
  const endpoint = `${root}/openings/${opening.slug}/blueprint`;
  const getBlueprint = async () => (await (await hiring.request.get(endpoint)).json()) as Blueprint;
  await hiring.goto(url);
  await hiring.getByRole('tab', { name: 'Interview blueprint', exact: true }).click();
  const plan = hiring.getByRole('region', { name: 'Plan', exact: true });
  await plan.getByLabel('Blueprint name', { exact: true }).fill('My interview plan');
  await plan.getByLabel('Interview budget (minutes)', { exact: true }).fill('30');
  await plan.getByRole('button', { name: 'Add section', exact: true }).click();
  await hiring
    .getByRole('dialog')
    .getByLabel('Section title', { exact: true })
    .fill('Technical discussion');
  await hiring
    .getByRole('dialog')
    .getByLabel('Responsible role', { exact: true })
    .fill('Technical interviewer');
  await hiring
    .getByRole('dialog')
    .getByLabel('Section budget (minutes)', { exact: true })
    .fill('40');
  await hiring
    .getByRole('dialog')
    .getByRole('checkbox', { name: 'Backend engineering', exact: true })
    .check();
  await hiring
    .getByRole('dialog', { name: 'Technical discussion', exact: true })
    .getByRole('button', { name: 'Close', exact: true })
    .click();
  await expect(
    plan.getByText('Known section allocations exceed the overall interview budget.', {
      exact: true,
    }),
  ).toBeVisible();
  await expect.poll(async () => (await getBlueprint()).content.sections[0]?.minutes).toBe(40);
  await plan
    .getByLabel('Background notes', { exact: true })
    .fill('Keep at least 10 minutes for candidate questions.');
  await expect(
    plan.getByRole('region', { name: 'Budget and coverage review', exact: true }),
  ).toBeVisible();
  await expect(
    plan.getByText('Known section allocations exceed the overall interview budget.', {
      exact: true,
    }),
  ).toBeVisible();
  await expect
    .poll(async () => (await getBlueprint()).context)
    .toBe('Keep at least 10 minutes for candidate questions.');
  await hiring.reload();
  await hiring.getByRole('tab', { name: 'Interview blueprint', exact: true }).click();
  await expect(plan.getByLabel('Blueprint name', { exact: true })).toHaveValue('My interview plan');
  // Reset only this test's blueprint through its ordinary authorized API, then exercise new drafting.
  let saved = await getBlueprint();
  const expanded = await hiring.request.put(endpoint, {
    headers,
    data: {
      content: {
        ...saved.content,
        totalMinutes: 60,
        sections: Array.from({ length: 12 }, (_, index) => ({
          key: `section-${index}`,
          title: `Section ${index + 1}`,
          objective: '',
          responsibility: 'PM',
          minutes: 5,
          criterionSlugs: [],
        })),
      },
      context: '',
      expectedVersion: saved.version,
      expectedSourceVersion: saved.sourceVersion,
    },
  });
  expect(expanded.ok()).toBe(true);
  await hiring.reload();
  await hiring.getByRole('tab', { name: 'Interview blueprint', exact: true }).click();
  await expect(plan.getByRole('button', { name: 'Section 12', exact: true })).toBeVisible();
  saved = await getBlueprint();

  expect(
    (
      await hiring.request.put(endpoint, {
        headers,
        data: {
          content: { name: '', description: '', totalMinutes: 60, sections: [] },
          context: 'Keep PM handoffs explicit.',
          expectedVersion: saved.version,
          expectedSourceVersion: saved.sourceVersion,
        },
      })
    ).ok(),
  ).toBe(true);
  await hiring.reload();
  await hiring.getByRole('tab', { name: 'Interview blueprint', exact: true }).click();
  const assistant = hiring.getByRole('region', { name: 'Drafting assistant', exact: true });
  await expect(assistant).toBeHidden();
  await hiring
    .getByRole('group', { name: 'Authoring layout', exact: true })
    .getByRole('button', { name: 'Split view', exact: true })
    .click();
  await expect(
    assistant.getByLabel('Additional instructions (optional)', { exact: true }),
  ).toBeEmpty();
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeEnabled();
  expect((await getBlueprint()).content.sections).toHaveLength(0);
  await hiring.reload();
  await hiring.getByRole('tab', { name: 'Interview blueprint', exact: true }).click();
  await hiring
    .getByRole('group', { name: 'Authoring layout', exact: true })
    .getByRole('button', { name: 'Split view', exact: true })
    .click();
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeEnabled();
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Keep all sections and budgets. Refine the overall description.');
  const refinement = hiring.waitForResponse(
    (response) => response.request().method() === 'POST' && response.url().endsWith('/refine'),
  );
  await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
  expect((await refinement).ok()).toBe(true);
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeEnabled();
  await expect
    .poll(async () => {
      const conversation = (await (
        await hiring.request.get(`${endpoint}/conversation`)
      ).json()) as Conversation;
      return conversation.messages.filter((message) => message.role === 'user').length;
    })
    .toBe(2);
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect(
    plan.getByRole('button', { name: 'Technical discussion', exact: true }),
  ).toBeVisible();
  saved = await getBlueprint();
  expect(saved.content.sections).toHaveLength(4);
  expect(saved.analysis.allocatedMinutes).toBe(60);
  await plan.getByRole('button', { name: 'Technical discussion', exact: true }).click();
  await hiring.getByRole('dialog').getByRole('button', { name: 'Move down', exact: true }).click();
  await expect.poll(async () => (await getBlueprint()).content.sections[2]?.key).toBe('technical');
  await hiring
    .getByRole('dialog', { name: 'Technical discussion', exact: true })
    .getByRole('button', { name: 'Close', exact: true })
    .click();
  await expect(plan.getByText(/Handoff at minute/).first()).toBeVisible();
  await hiring.screenshot({ path: '.artifacts/hiring/blueprints/desktop.png', fullPage: true });
  await plan.getByRole('button', { name: 'Technical discussion', exact: true }).click();
  await hiring.setViewportSize({ width: 390, height: 844 });
  const sectionPanel = hiring.getByRole('dialog', { name: 'Technical discussion', exact: true });
  await expect(sectionPanel.getByLabel('Section title', { exact: true })).toHaveValue(
    'Technical discussion',
  );
  await sectionPanel.getByRole('button', { name: 'Close', exact: true }).click();
  await expect(
    plan.getByRole('button', { name: 'Technical discussion', exact: true }),
  ).toBeFocused();
  await expect(hiring.getByRole('button', { name: 'Assistant', exact: true })).toBeVisible();
  await hiring.getByRole('button', { name: 'Assistant', exact: true }).click();
  await expect(
    assistant.getByLabel('Additional instructions (optional)', { exact: true }),
  ).toBeVisible();
  await hiring
    .getByRole('group', { name: 'Authoring workspace', exact: true })
    .getByRole('button', { name: 'Plan', exact: true })
    .click();
  expect(await hiring.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
    true,
  );
  await hiring.screenshot({ path: '.artifacts/hiring/blueprints/mobile.png', fullPage: true });
  const blueprintTabs = hiring.getByRole('tablist', { name: 'Interview blueprint', exact: true });
  await blueprintTabs.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(
    hiring.getByText('Blueprint proposal applied', { exact: true }).first(),
  ).toBeVisible();
  expect(
    (
      await hiring.request.put(endpoint, {
        data: {
          content: saved.content,
          context: '',
          expectedVersion: saved.version,
          expectedSourceVersion: saved.sourceVersion,
        },
      })
    ).status(),
  ).toBe(400);
});
