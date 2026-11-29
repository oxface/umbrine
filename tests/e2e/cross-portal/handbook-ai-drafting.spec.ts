import type { components } from '../../../packages/api-client/src/generated/api';
import { employeeOrigin, organizationOrigin } from '../environment';
import { expect, newAppContext, test } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { expectSaved, expectScreen, openPopup } from '../readiness';
import { fundOrganization } from '../workforce';

test('Handbook editors refine and edit an AI proposal before a publisher releases it', async ({
  browser,
  page,
}, testInfo) => {
  test.slow();
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto('/');
  const suffix = Date.now().toString(36);
  await register(page, `policy-editor-${suffix}`, `policy-editor-${suffix}@example.test`, {
    first: 'Casey',
    last: 'Morgan',
  });
  const slug = await createOrganization(page, 'Northstar Studio');
  await fundOrganization(browser, slug);
  const api = `/api/organizations/${slug}`;
  const sessionResponse = await page.request.get('/api/session');
  await expect(sessionResponse).toBeOK();
  const session: components['schemas']['SessionResponse'] = await sessionResponse.json();
  const grant = (id: string, permission: string) =>
    page.request.put(`${api}/business-grants/${id}`, {
      headers: { 'X-CSRF-TOKEN': session.csrfToken },
      data: { permission, isGranted: true, expectedVersion: 0 },
    });
  await expect(await grant(session.user.id, 'handbook.pages.manage-drafts')).toBeOK();

  const publisherEmail = `policy-publisher-${suffix}@example.test`;
  await page.getByRole('tab', { name: 'Membership', exact: true }).click();
  await page.getByLabel('Recipient email').fill(publisherEmail);
  await page.getByRole('button', { name: 'Send invitation', exact: true }).click();
  const invitation = page.getByLabel('Invitation link', { exact: true });
  await expect(invitation).toBeVisible();
  const publisherContext = await newAppContext(browser);
  try {
    const publisher = await publisherContext.newPage();
    await publisher.setViewportSize({ width: 1440, height: 1000 });
    await publisher.goto(await invitation.inputValue());
    await register(publisher, `policy-publisher-${suffix}`, publisherEmail, {
      first: 'Taylor',
      last: 'Rivera',
    });
    await publisher.getByRole('button', { name: 'Accept invitation', exact: true }).click();
    await expect(
      publisher.getByRole('link', { name: 'Open organization', exact: true }),
    ).toBeVisible();
    const publisherSession = await publisher.request.get('/api/session');
    await expect(publisherSession).toBeOK();
    const { user }: components['schemas']['SessionResponse'] = await publisherSession.json();
    await expect(await grant(user.id, 'handbook.pages.publish')).toBeOK();

    const handbook = `${organizationOrigin}/organizations/${slug}/handbook/pages`;
    const editorUrl = `${handbook}/remote-work-policy`;
    await page.goto(handbook);
    const newPage = page.getByRole('button', { name: 'New page', exact: true });
    await expectScreen(page, handbook, newPage);
    await newPage.click();
    await page.getByLabel('Title', { exact: true }).fill('Remote work policy');
    await page.getByLabel('Page address', { exact: true }).fill('remote-work-policy');
    await page.getByRole('button', { name: 'Create draft', exact: true }).click();
    const launch = page.getByRole('button', { name: 'Draft with AI', exact: true });
    await expectScreen(page, editorUrl, launch);
    await expect(page.getByRole('button', { name: 'Publish page', exact: true })).toHaveCount(0);
    const markdown = page.getByLabel('Markdown content', { exact: true });
    const editorNote = 'Use this policy when planning your week.';
    await markdown.fill(editorNote);
    await launch.click();
    const assistant = page.getByRole('dialog', { name: 'Draft with AI', exact: true });
    await assistant
      .getByLabel('Policy notes', { exact: true })
      .fill(
        'Up to two remote days weekly. Add days to the team calendar by Monday at noon. Ask your manager before changing an agreed day. Attend on-site customer workshops unless your manager approves an exception.',
      );
    await page.screenshot({
      path: testInfo.outputPath('handbook-policy-notes.png'),
      animations: 'disabled',
    });
    await assistant.getByRole('button', { name: 'Generate proposal', exact: true }).click();
    const firstHeading = assistant.getByRole('heading', {
      name: 'Plan your remote days',
      exact: true,
    });
    await expect(firstHeading).toBeVisible();
    await page.screenshot({
      path: testInfo.outputPath('handbook-proposal.png'),
      animations: 'disabled',
    });

    const close = assistant.getByRole('button', { name: 'Close', exact: true });
    await close.click();
    await expect(markdown).toHaveValue(editorNote);
    await page.getByRole('button', { name: 'Save draft', exact: true }).click();
    await expectSaved(page);
    const publicationHint = 'The saved draft needs these fields before it can be published.';
    await expect(page.getByText(publicationHint, { exact: true })).toBeVisible();
    await publisher.goto(editorUrl);
    const publish = publisher.getByRole('button', { name: 'Publish page', exact: true });
    await expectScreen(publisher, editorUrl, publish);
    await expect(publisher.getByLabel('Section', { exact: true })).toBeDisabled();
    await expect(publish).toBeDisabled();
    await expect(publish).toHaveAccessibleDescription(`${publicationHint} Section`);

    // Persist the exact source snapshot, then generate a fresh proposal against the saved version.
    await page.getByLabel('Section', { exact: true }).fill('Workplace policies');
    await page.getByRole('button', { name: 'Save draft', exact: true }).click();
    await expectSaved(page);
    await launch.click();
    const useProposal = assistant.getByRole('button', { name: 'Use in draft', exact: true });
    await expect(useProposal).toBeDisabled();
    await assistant
      .getByLabel('Policy notes', { exact: true })
      .fill('Use only the supplied remote-work notes to draft the current page.');
    await assistant.getByRole('button', { name: 'Generate proposal', exact: true }).click();
    await expect(useProposal).toBeEnabled();
    await close.click();
    await page.reload();
    await expectScreen(page, editorUrl, launch);
    await launch.click();
    await expect(firstHeading).toBeVisible();
    await assistant
      .getByLabel('Refinement notes', { exact: true })
      .fill('Put the preparation steps in a checklist. Keep the workshop exception.');
    await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
    await expect(
      assistant.getByRole('heading', { name: 'Before working remotely', exact: true }),
    ).toBeVisible();
    await page.screenshot({
      path: testInfo.outputPath('handbook-refined-proposal.png'),
      animations: 'disabled',
    });
    await close.click();
    await markdown.fill('A newer unsaved manual edit.');
    await launch.click();
    await expect(useProposal).toBeDisabled();
    await close.click();
    await markdown.fill(editorNote);
    await launch.click();
    await useProposal.click();
    const adopted = await markdown.inputValue();
    expect(adopted).toContain('## Before working remotely');
    const manualLine = 'If you are unsure about a workshop, check the customer calendar.';
    await markdown.fill(`${adopted}\n\n${manualLine}`);
    await page.getByRole('button', { name: 'Preview', exact: true }).click();
    await expect(page.getByText(manualLine, { exact: true })).toBeVisible();
    await page.getByRole('button', { name: 'Save draft', exact: true }).click();
    await expectSaved(page);
    await page.screenshot({
      path: testInfo.outputPath('handbook-edited-draft.png'),
      animations: 'disabled',
    });

    const reader = await publisherContext.newPage();
    await reader.goto(employeeOrigin);
    await openPopup(
      reader.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
      reader.getByRole('dialog'),
    );
    await reader.getByRole('link', { name: 'Handbook', exact: true }).click();
    await expect(reader.getByText('No Handbook pages have been published.')).toBeVisible();

    await publisher.reload();
    await expectScreen(publisher, editorUrl, publish);
    await expect(publish).toBeEnabled();
    await expect(publisher.getByText(manualLine, { exact: true })).toBeVisible();
    await expect(publisher.getByRole('button', { name: 'Draft with AI', exact: true })).toHaveCount(
      0,
    );
    expect(
      (
        await publisher.request.get(
          `${api}/handbook/authoring/pages/remote-work-policy/draft-assistant`,
        )
      ).status(),
    ).toBe(403);
    await publish.click();
    await expectSaved(publisher);
    await publisher.screenshot({
      path: testInfo.outputPath('handbook-published-by-reviewer.png'),
      animations: 'disabled',
    });

    await reader.reload();
    const navigation = reader.getByRole('navigation', { name: 'Handbook pages', exact: true });
    await navigation.getByRole('link', { name: 'Remote work policy', exact: true }).click();
    const article = reader.getByRole('article');
    await expect(
      article.getByRole('heading', { name: 'Before working remotely', exact: true }),
    ).toBeVisible();
    await expect(article.getByText(manualLine, { exact: true })).toBeVisible();
    await reader.screenshot({
      path: testInfo.outputPath('handbook-employee-published.png'),
      animations: 'disabled',
    });
    await reader.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(reader);
    await reader.screenshot({
      path: testInfo.outputPath('handbook-employee-mobile.png'),
      animations: 'disabled',
      fullPage: true,
    });
  } finally {
    await publisherContext.close();
  }
});
