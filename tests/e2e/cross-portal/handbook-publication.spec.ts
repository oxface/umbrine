import { employeeOrigin } from '../environment';
import { expect, test } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { readMail } from '../mail';
import { createOrganization } from '../organizations';
import { expectSaved, expectScreen, openPopup } from '../readiness';

const publishedMarkdown = `## Requesting time off

Plan time off in advance and agree cover for work that needs attention while you are away.

| Step | What to do |
| --- | --- |
| 1 | Check the working calendar for the dates you need. |
| 2 | Choose a colleague who can cover urgent work. |
| 3 | Submit your leave request and wait for confirmation. |

If your plans change, notify your approver and covering colleague.`;

test('Handbook draft import and explicit publication control what employees read', async ({
  page,
  context,
}, testInfo) => {
  await page.setViewportSize({ width: 1440, height: 900 });
  await page.goto('/');
  const author = `handbook-author-${Date.now()}`;
  await register(page, author);
  const organizationSlug = await createOrganization(page, 'Northstar Studio');
  const session = await (await page.request.get('/api/session')).json();

  for (const permission of ['handbook.pages.manage-drafts', 'handbook.pages.publish']) {
    const response = await page.request.put(
      `/api/organizations/${organizationSlug}/business-grants/${session.user.id}`,
      {
        headers: { 'X-CSRF-TOKEN': session.csrfToken },
        data: { permission, isGranted: true, expectedVersion: 0 },
      },
    );
    await expect(response).toBeOK();
  }

  await page.reload();
  await openPopup(
    page.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
    page.getByRole('dialog'),
  );
  await page.getByRole('link', { name: 'Handbook authoring', exact: true }).click();
  await page.getByRole('button', { name: 'New page', exact: true }).click();
  await page.getByLabel('Title', { exact: true }).fill('Vacation policy');
  await page.getByLabel('Page address', { exact: true }).fill('vacation-policy');
  await page.getByRole('button', { name: 'Create draft', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Vacation policy', exact: true })).toBeVisible();
  await page.getByLabel('Section', { exact: true }).fill('Time off');
  const positions = await Promise.all(
    ['Title', 'Section', 'Position'].map(async (label) =>
      page
        .getByLabel(label, { exact: true })
        .evaluate((field) => field.getBoundingClientRect().top),
    ),
  );
  expect(new Set(positions).size).toBe(1);
  await page.getByLabel('Import .md', { exact: true }).setInputFiles({
    name: 'vacation-policy.md',
    mimeType: 'text/markdown',
    buffer: Buffer.from(publishedMarkdown),
  });
  const markdown = page.getByLabel('Markdown content', { exact: true });
  await expect(markdown).toHaveValue(publishedMarkdown);
  await page.getByRole('button', { name: 'Preview', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: 'Requesting time off', exact: true }),
  ).toBeVisible();
  await page.getByRole('button', { name: 'Save draft', exact: true }).click();
  await expectSaved(page);

  const reader = await context.newPage();
  await reader.goto(employeeOrigin);
  await openPopup(
    reader.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
    reader.getByRole('dialog'),
  );
  await reader.getByRole('link', { name: 'Handbook', exact: true }).click();
  await expect(reader.getByText('No Handbook pages have been published.')).toBeVisible();

  await page.getByRole('button', { name: 'Publish page', exact: true }).click();
  await expect(page.getByText('Page published.', { exact: true })).toBeVisible();
  await page.screenshot({ path: testInfo.outputPath('handbook-author.png'), fullPage: true });

  const notificationsUrl = `${employeeOrigin}/organizations/${organizationSlug}/notifications`;
  const homeUrl = `${employeeOrigin}/organizations/${organizationSlug}/home`;
  await reader.goto(employeeOrigin);
  const updates = reader.getByRole('region', { name: 'Recent updates', exact: true });
  await expectScreen(reader, homeUrl, updates);
  await expect(updates.getByText('Vacation policy', { exact: true })).toBeVisible();
  await updates.getByRole('link', { name: 'Open Notifications', exact: true }).click();
  const publication = reader.getByRole('link', { name: 'Open Handbook page', exact: true });
  await expectScreen(reader, notificationsUrl, publication);
  const publicationLink = await publication.getAttribute('href');
  const email = await readMail(
    reader,
    `${author}@example.test`,
    /^Handbook page published$/,
    publicationLink!,
  );
  expect(email.Text).not.toContain('Requesting time off');
  await reader.screenshot({
    path: testInfo.outputPath('handbook-publication-notification.png'),
    fullPage: true,
  });
  await publication.click();
  const navigation = reader.getByRole('navigation', { name: 'Handbook pages', exact: true });
  await expect(navigation.getByRole('link')).toHaveText(['Working calendar', 'Vacation policy']);
  const vacationPolicy = navigation.getByRole('link', { name: 'Vacation policy', exact: true });
  await expect(
    reader.getByRole('heading', { name: 'Requesting time off', exact: true }),
  ).toBeVisible();
  await expect(vacationPolicy).toHaveAttribute('aria-current', 'page');
  await expect(reader.getByRole('article').getByRole('table')).toBeVisible();
  await reader.screenshot({ path: testInfo.outputPath('handbook-reader.png'), fullPage: true });

  await page.getByRole('button', { name: 'Edit source', exact: true }).click();
  await markdown.fill('## Draft change\n\nKeep this change private until publication.');
  await page.getByRole('button', { name: 'Save draft', exact: true }).click();
  await expectSaved(page);
  await expect(page.getByText('Unpublished changes', { exact: true })).toBeVisible();

  await reader.reload();
  await expect(
    reader.getByRole('heading', { name: 'Requesting time off', exact: true }),
  ).toBeVisible();
  await expect(reader.getByRole('heading', { name: 'Draft change', exact: true })).toHaveCount(0);
  await reader.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(reader);
  const mobileNavigation = reader.getByRole('button', { name: 'Handbook pages', exact: true });
  await mobileNavigation.click();
  await expect(vacationPolicy).toHaveAttribute('aria-current', 'page');
  await vacationPolicy.click();
  await expect(mobileNavigation).toHaveAttribute('aria-expanded', 'false');
  await reader.screenshot({
    path: testInfo.outputPath('handbook-reader-mobile.png'),
    fullPage: true,
  });
  await reader.goto(notificationsUrl);
  const preference = reader.getByRole('checkbox', {
    name: 'Email me workflow notifications',
    exact: true,
  });
  await expectScreen(reader, notificationsUrl, preference);
  await expect(preference).toBeChecked();
  await preference.click();
  await expectSaved(reader);
  await reader.reload();
  await expectScreen(reader, notificationsUrl, preference);
  await expect(preference).not.toBeChecked();
  await expect(publication).toBeVisible();
  await reader.screenshot({
    path: testInfo.outputPath('notification-email-preference-mobile.png'),
  });
  await reader.close();
});
