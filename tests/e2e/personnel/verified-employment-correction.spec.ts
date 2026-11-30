import type { components } from '../../../packages/api-client/src/generated/api';
import { organizationOrigin, personnelOrigin } from '../environment';
import { expect, newAppContext, test, type APIResponse } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { expectSaved, expectScreen } from '../readiness';

type Schema = components['schemas'];

async function read<T>(response: APIResponse): Promise<T> {
  await expect(response).toBeOK();
  return response.json() as Promise<T>;
}

test('assigned HR proposes an imported employment correction and a separate approver applies it', async ({
  page,
  browser,
}) => {
  const approvalContext = await newAppContext(browser);
  try {
    const stamp = Date.now().toString(36);
    const approval = await approvalContext.newPage();
    const auditor = `correction-auditor-${stamp}`;
    const auditorEmail = `${auditor}@example.test`;
    await page.goto(organizationOrigin);
    await register(page, `correction-hr-${stamp}`);
    const organizationSlug = await createOrganization(page, `Employment correction ${stamp}`);
    const root = `/api/organizations/${organizationSlug}`;
    const account = await read<Schema['SessionResponse']>(await page.request.get('/api/session'));
    const headers = { 'X-CSRF-TOKEN': account.csrfToken };

    await approval.goto(organizationOrigin);
    await register(approval, auditor, auditorEmail, { first: 'Morgan', last: 'Auditor' });
    await expect(
      approval.getByRole('heading', { name: 'Your organizations', exact: true }),
    ).toBeVisible();
    const reviewer = await read<Schema['SessionResponse']>(
      await approval.request.get('/api/session'),
    );
    const invitation = await read<Schema['CreatedInvitation']>(
      await page.request.post(`${root}/invitations`, { headers, data: { email: auditorEmail } }),
    );
    await expect(
      await approval.request.post(`/api/invitations/${invitation.token}/accept`, {
        headers: { 'X-CSRF-TOKEN': reviewer.csrfToken },
      }),
    ).toBeOK();

    for (const [userId, permission] of [
      [account.user.id, 'personnel.people.manage'],
      [account.user.id, 'personnel.people.assign-hr'],
      [account.user.id, 'personnel.employment.approve-corrections'],
      [reviewer.user.id, 'personnel.people.view'],
      [reviewer.user.id, 'personnel.employment.approve-corrections'],
    ]) {
      await expect(
        await page.request.put(`${root}/business-grants/${userId}`, {
          headers,
          data: { permission, isGranted: true, expectedVersion: 0 },
        }),
      ).toBeOK();
    }

    const people = `${root}/personnel/people`;
    async function importCsv(path: string, csv: string) {
      const preview = await read<Schema['BaselineImportPreview']>(
        await page.request.post(`${path}/preview`, { headers, data: { csv } }),
      );
      expect(preview.revision).toBeTruthy();
      await expect(
        await page.request.post(`${path}/apply`, {
          headers,
          data: { csv, revision: preview.revision },
        }),
      ).toBeOK();
    }

    await importCsv(
      `${people}/baseline-import`,
      'person_source_key_v1,display_name,contact_email\nov-12,Riley Vale,\n',
    );
    await importCsv(
      `${people}/baseline-import/employment`,
      'person_source_key_v1,starts_on,verification_source\nov-12,2024-01-17,PreviousHrSystem\n',
    );

    const [person] = await read<Schema['PersonSummary'][]>(await page.request.get(people));
    const detail = await read<Schema['PersonDetail']>(
      await page.request.get(`${people}/${person.slug}`),
    );
    await expect(
      await page.request.put(`${people}/${person.slug}/responsible-hr`, {
        headers,
        data: { userId: account.user.id, isAssigned: true, expectedVersion: detail.version },
      }),
    ).toBeOK();

    const personUrl = `${personnelOrigin}/organizations/${organizationSlug}/people/${person.slug}`;
    const employmentUrl = `${personUrl}?tab=employment`;
    await page.goto(employmentUrl);
    const work = page.getByRole('region', { name: 'Employment', exact: true });
    await expectScreen(page, employmentUrl, work);
    await work.getByRole('button', { name: 'Propose employment correction' }).click();
    const proposal = page.getByRole('dialog', { name: 'Propose employment correction' });
    await proposal.getByLabel('First day of employment').fill('2024-01-15');
    await proposal.getByLabel('Evidence reference').fill('OV-12 signed agreement');
    await proposal
      .getByLabel('Reason for correction')
      .fill('The migration file held the orientation date.');
    await proposal.getByRole('button', { name: 'Submit for approval' }).click();
    await expectSaved(work);
    await expect(work.getByText('Jan 17, 2024')).toBeVisible();

    await work.getByRole('button', { name: 'Review employment correction' }).click();
    const proposerView = page.getByRole('dialog', { name: 'Review employment correction' });
    await expect(
      proposerView.getByRole('button', { name: 'Confirm and apply correction' }),
    ).toHaveCount(0);

    await approval.setViewportSize({ width: 390, height: 844 });
    await approval.goto(employmentUrl);
    const reviewWork = approval.getByRole('region', { name: 'Employment', exact: true });
    await expectScreen(approval, employmentUrl, reviewWork);
    await reviewWork.getByRole('button', { name: 'Review employment correction' }).click();
    const review = approval.getByRole('dialog', { name: 'Review employment correction' });
    await expect(review.getByText('OV-12 signed agreement')).toBeVisible();
    await expect(review.getByText('Jan 17, 2024 · Previous HR system')).toBeVisible();
    await expect(review.getByText('Jan 15, 2024 · Previous HR system')).toBeVisible();
    await expectNoHorizontalOverflow(approval);
    await review.getByRole('button', { name: 'Confirm and apply correction' }).click();
    await expectSaved(reviewWork);
    await expect(reviewWork.getByText('Jan 15, 2024')).toBeVisible();
    await approval.getByRole('tab', { name: 'History', exact: true }).click();
    await expect(
      approval.getByText('Employment correction applied', { exact: true }),
    ).toBeVisible();
    await expect(
      approval.getByText('Employment correction proposed', { exact: true }),
    ).toBeVisible();
  } finally {
    await approvalContext.close();
  }
});
