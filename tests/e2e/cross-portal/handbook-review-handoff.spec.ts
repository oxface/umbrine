import type { components } from '../../../packages/api-client/src/generated/api';
import { employeeOrigin, organizationOrigin } from '../environment';
import { expect, newAppContext, test, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen } from '../readiness';

type Schema = components['schemas'];

async function session(page: Page) {
  const response = await page.request.get('/api/session');
  await expect(response).toBeOK();
  return (await response.json()) as Schema['SessionResponse'];
}

async function requestReview(page: Page, publisher: string) {
  await page.getByRole('button', { name: 'Request review', exact: true }).click();
  const select = page.getByRole('combobox', { name: 'Publisher', exact: true });
  await select.fill(publisher);
  await chooseOption(select, page.getByRole('option', { name: publisher, exact: true }));
  await page.getByRole('button', { name: 'Send review request', exact: true }).click();
  const review = page.getByRole('region', { name: 'Draft review', exact: true });
  await expect(review.getByText('Awaiting review', { exact: true })).toBeVisible();
}

test('a Handbook author resubmits a returned draft and another publisher closes the review', async ({
  page: author,
  browser,
}) => {
  test.slow();
  const reviewerContext = await newAppContext(browser);
  const publisherContext = await newAppContext(browser);
  const employeeContext = await newAppContext(browser);
  try {
    await author.goto(organizationOrigin);
    const stamp = Date.now();
    const authorName = { first: 'Elira', last: 'Vale' };
    await register(author, `handbook-author-${stamp}`, undefined, authorName);
    const slug = await createOrganization(author, 'Orlith Handbook');
    const api = `/api/organizations/${slug}`;
    const account = await session(author);
    const headers = { 'X-CSRF-TOKEN': account.csrfToken };

    async function grant(userId: string, permission: string) {
      await expect(
        await author.request.put(`${api}/business-grants/${userId}`, {
          headers,
          data: { permission, isGranted: true, expectedVersion: 0 },
        }),
      ).toBeOK();
    }

    async function admit(page: Page, name: { first: string; last: string }, role: string) {
      const username = `handbook-${role}-${stamp}`;
      const email = `${username}@example.test`;
      const invitation = await author.request.post(`${api}/invitations`, {
        headers,
        data: { email },
      });
      await expect(invitation).toBeOK();
      const { token } = (await invitation.json()) as Schema['CreatedInvitation'];
      await page.goto(`${organizationOrigin}/invitations/${token}`);
      await register(page, username, email, name);
      await page.getByRole('button', { name: 'Accept invitation', exact: true }).click();
      await expect(
        page.getByRole('link', { name: 'Open organization', exact: true }),
      ).toBeVisible();
      return session(page);
    }

    await grant(account.user.id, 'handbook.pages.manage-drafts');
    const reviewer = await reviewerContext.newPage();
    const reviewerAccount = await admit(reviewer, { first: 'Maelis', last: 'Dorne' }, 'reviewer');
    await grant(reviewerAccount.user.id, 'handbook.pages.publish');
    const publisher = await publisherContext.newPage();
    const publisherAccount = await admit(
      publisher,
      { first: 'Maelis', last: 'Dorne' },
      'publisher',
    );
    await grant(publisherAccount.user.id, 'handbook.pages.publish');
    const employee = await employeeContext.newPage();
    await admit(employee, { first: 'Tavira', last: 'Reed' }, 'reader');

    const library = `${organizationOrigin}/organizations/${slug}/handbook/pages`;
    const title = 'Equipment returns';
    const draft = `${library}/equipment-returns`;
    await author.goto(library);
    const newPage = author.getByRole('button', { name: 'New page', exact: true });
    await expectScreen(author, library, newPage);
    await newPage.click();
    await author.getByLabel('Title', { exact: true }).fill(title);
    await author.getByLabel('Page address', { exact: true }).fill('equipment-returns');
    await author.getByRole('button', { name: 'Create draft', exact: true }).click();
    await expectScreen(author, draft, author.getByRole('heading', { name: title, exact: true }));
    await author
      .getByLabel('Markdown content', { exact: true })
      .fill('## Badge return instructions');
    await author.getByRole('button', { name: 'Save draft', exact: true }).click();
    await expectSaved(author);
    await expect(author.getByRole('button', { name: 'Publish page', exact: true })).toHaveCount(0);
    const reviewerOption = `${reviewerAccount.user.displayName} (account ${reviewerAccount.user.id})`;
    await requestReview(author, reviewerOption);

    await reviewer.goto(library);
    const awaiting = reviewer.getByRole('button', { name: 'Awaiting my review', exact: true });
    await expectScreen(reviewer, library, awaiting);
    await awaiting.click();
    await reviewer.getByRole('link', { name: new RegExp(title) }).click();
    await expectScreen(
      reviewer,
      draft,
      reviewer.getByRole('heading', { name: title, exact: true }),
    );
    const reviewerPanel = reviewer.getByRole('region', { name: 'Draft review', exact: true });
    const returnDraft = reviewerPanel.getByRole('button', {
      name: 'Return for changes',
      exact: true,
    });
    await returnDraft.click();
    await expect(returnDraft).toBeDisabled();
    const reason = 'Please choose the Workplace section.';
    await reviewerPanel.getByLabel('Reason for return', { exact: true }).fill(reason);
    await returnDraft.click();
    await expect(reviewerPanel.getByText('Returned for changes', { exact: true })).toBeVisible();

    await author.reload();
    await expectScreen(author, draft, author.getByText(reason, { exact: true }));
    await author.getByLabel('Section', { exact: true }).fill('Workplace');
    await author.getByRole('button', { name: 'Save draft', exact: true }).click();
    await expectSaved(author);
    await requestReview(author, reviewerOption);

    await reviewer.goto(library);
    await expectScreen(reviewer, library, awaiting);
    await awaiting.click();
    await reviewer.getByRole('link', { name: new RegExp(title) }).click();
    await expectScreen(reviewer, draft, reviewerPanel);
    await expect(reviewer.getByLabel('Section', { exact: true })).toHaveValue('Workplace');
    await expect(reviewerPanel.getByText('Awaiting review', { exact: true })).toBeVisible();

    const readerPage = `${employeeOrigin}/organizations/${slug}/handbook/pages/equipment-returns`;
    await employee.goto(readerPage);
    await expect(
      employee.getByRole('heading', { name: 'Badge return instructions', exact: true }),
    ).toHaveCount(0);
    const publishedBefore = await employee.request.get(
      `${employeeOrigin}${api}/handbook/pages/equipment-returns`,
    );
    expect(publishedBefore.status()).toBe(404);

    await publisher.setViewportSize({ width: 390, height: 844 });
    await publisher.goto(draft);
    const publish = publisher.getByRole('button', { name: 'Publish page', exact: true });
    await expectScreen(publisher, draft, publish);
    await expectNoHorizontalOverflow(publisher);
    await expect(
      publisher.getByRole('button', { name: 'Return for changes', exact: true }),
    ).toHaveCount(0);
    await publish.click();
    const closed = publisher.getByRole('region', { name: 'Draft review', exact: true });
    await expect(closed.getByText('Review closed by publication', { exact: true })).toBeVisible();
    await expect(
      closed.getByText(
        `Maelis Dorne (account ${publisherAccount.user.id}) published saved revision`,
        {
          exact: false,
        },
      ),
    ).toBeVisible();

    await reviewer.goto(library);
    await expectScreen(reviewer, library, awaiting);
    await awaiting.click();
    await expect(reviewer.getByText('No drafts are awaiting your review.')).toBeVisible();
    await employee.reload();
    await expectScreen(
      employee,
      readerPage,
      employee.getByRole('heading', { name: 'Badge return instructions', exact: true }),
    );
    await expect(employee.getByText('Review closed by publication', { exact: true })).toHaveCount(
      0,
    );
  } finally {
    await reviewerContext.close();
    await publisherContext.close();
    await employeeContext.close();
  }
});
