import type { components } from '../../../packages/api-client/src/generated/api';
import { growthOrigin, organizationOrigin, personnelOrigin } from '../environment';
import { expect, test, type APIResponse } from '../fixtures';
import { register } from '../identity';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen } from '../readiness';

type Schema = components['schemas'];

async function read<T>(response: APIResponse): Promise<T> {
  await expect(response).toBeOK();
  return response.json();
}

test('Organization displays a cross-unit manager and Growth plans meeting attendance separately', async ({
  page,
}, testInfo) => {
  test.setTimeout(120_000);
  await page.goto(organizationOrigin);
  await register(page, `management-connections-${Date.now()}`);
  const name = 'Aster Studio';
  const slug = await createOrganization(page, name);
  const organizationUrl = page.url();
  const root = `/api/organizations/${slug}`;
  const session = await read<Schema['SessionResponse']>(await page.request.get('/api/session'));
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  for (const permission of [
    'organization.structure.manage',
    'personnel.people.manage',
    'personnel.people.manage-affiliations',
    'personnel.people.manage-reporting-lines',
    'personnel.people.link-accounts',
    'personnel.people.assign-hr',
    'growth.review.prepare',
  ]) {
    await expect(
      await page.request.put(`${root}/business-grants/${session.user.id}`, {
        headers,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    ).toBeOK();
  }
  async function createUnit(
    name: string,
    kind: 'Department' | 'BusinessUnit',
    expectedVersion: Schema['OrganizationStructureWorkspace']['version'],
  ) {
    return read<Schema['OrganizationStructureWorkspace']>(
      await page.request.post(`${root}/structure/definitions`, {
        headers,
        data: { name, kind, parentId: null, expectedVersion },
      }),
    );
  }
  const first = await createUnit('Engineering', 'Department', 0);
  const structure = await createUnit('Consulting', 'BusinessUnit', first.version);
  const engineering = structure.definitions.find((item) => item.name === 'Engineering')!;
  const consulting = structure.definitions.find((item) => item.name === 'Consulting')!;
  async function createPerson(displayName: string) {
    const draft = await read<Schema['PersonDetail']>(
      await page.request.post(`${root}/personnel/people`, {
        headers,
        data: { displayName, contactEmail: null },
      }),
    );
    return read<Schema['PersonDetail']>(
      await page.request.post(`${root}/personnel/people/${draft.slug}/apply`, {
        headers,
        data: { expectedVersion: draft.version },
      }),
    );
  }
  const employee = await createPerson('Riley Morgan');
  const manager = await createPerson('Jordan Vale');
  const employeePath = `${root}/personnel/people/${employee.slug}`;
  const managerPath = `${root}/personnel/people/${manager.slug}`;
  for (const [personPath, definitionId] of [
    [employeePath, engineering.id],
    [managerPath, consulting.id],
  ]) {
    await expect(
      await page.request.post(`${personPath}/affiliations`, {
        headers,
        data: { definitionId, startsOn: structure.today, endsOn: null, expectedVersion: 0 },
      }),
    ).toBeOK();
  }
  await expect(
    await page.request.put(`${managerPath}/account`, {
      headers,
      data: { expectedVersion: manager.version, userId: session.user.id },
    }),
  ).toBeOK();
  await expect(
    await page.request.put(`${employeePath}/responsible-hr`, {
      headers,
      data: { expectedVersion: employee.version, userId: session.user.id, isAssigned: true },
    }),
  ).toBeOK();
  await expect(
    await page.request.post(`${employeePath}/reporting-lines`, {
      headers,
      data: { managerId: manager.id, startsOn: structure.today, endsOn: null, expectedVersion: 0 },
    }),
  ).toBeOK();

  await page.setViewportSize({ width: 1440, height: 960 });
  await page.reload();
  await expectScreen(page, organizationUrl, page.getByRole('heading', { name, exact: true }));
  await page.getByRole('tab', { name: 'Structure', exact: true }).click();
  await page
    .getByRole('table', { name: 'Organizational units', exact: true })
    .getByRole('button', { name: 'Engineering', exact: true })
    .click();
  const unit = page.getByRole('dialog', { name: 'Engineering', exact: true });
  await expect(unit.getByRole('tab', { name: 'Unit leads', exact: true })).toBeVisible();
  await unit.getByRole('tab', { name: 'People', exact: true }).click();
  const unitPeople = unit.getByRole('table', { name: 'People', exact: true });
  const row = unitPeople.getByRole('row', { name: /Riley Morgan.*Jordan Vale/ });
  await expect(row).toBeVisible();
  await expect(row.getByRole('link', { name: 'Jordan Vale', exact: true })).toHaveAttribute(
    'href',
    `${personnelOrigin}/organizations/${slug}/people/${manager.slug}?tab=managers`,
  );
  await page.screenshot({
    path: testInfo.outputPath('unit-people-and-managers.png'),
    animations: 'disabled',
  });

  const review = await read<Schema['PerformanceReviewDetail']>(
    await page.request.post(`${root}/growth/performance-reviews`, {
      headers,
      data: { personSlug: employee.slug },
    }),
  );
  const reviewPage = await page.context().newPage();
  await reviewPage.setViewportSize({ width: 1440, height: 1000 });
  const reviewUrl = `${growthOrigin}/organizations/${slug}/performance-reviews/${review.id}`;
  const heading = reviewPage.getByRole('heading', { name: review.preparation.title, exact: true });
  await reviewPage.goto(reviewUrl);
  await expectScreen(reviewPage, reviewUrl, heading);
  const setup = reviewPage.getByRole('tabpanel', { name: 'Setup', exact: true });
  await expect(setup.getByText(/Direct manager as of .*Jordan Vale/)).toBeVisible();
  const suggested = setup
    .getByRole('table', { name: 'Participants and responsibilities', exact: true })
    .getByRole('row', { name: /Direct manager/ });
  await expect(suggested).toBeVisible();
  await setup
    .getByRole('heading', { name: 'Participants and responsibilities', exact: true })
    .scrollIntoViewIfNeeded();
  await reviewPage.screenshot({
    path: testInfo.outputPath('growth-direct-manager-suggestion.png'),
    animations: 'disabled',
  });

  const tab = reviewPage.getByRole('tab', { name: 'Meeting attendees', exact: true });
  await tab.click();
  const roster = reviewPage.getByRole('tabpanel', { name: 'Meeting attendees', exact: true });
  await expect(roster.getByText('Riley Morgan (employee)', { exact: true })).toBeVisible();
  await roster.getByRole('button', { name: 'Edit meeting attendees', exact: true }).click();
  const editor = reviewPage.getByRole('dialog', { name: 'Edit meeting attendees', exact: true });
  const picker = editor.getByRole('combobox', { name: 'Add attendee', exact: true });
  await picker.click();
  await chooseOption(
    picker,
    reviewPage.getByRole('option', { name: session.user.displayName, exact: true }),
  );
  await editor.getByRole('button', { name: 'Save attendees', exact: true }).click();
  await expectSaved(roster);
  await expect(roster.getByText(session.user.displayName, { exact: true })).toBeVisible();
  await reviewPage.screenshot({
    path: testInfo.outputPath('growth-meeting-attendees.png'),
    animations: 'disabled',
  });

  const persisted = await read<Schema['PerformanceReviewDetail']>(
    await page.request.get(`${root}/growth/performance-reviews/${review.id}`),
  );
  expect(persisted.participants).toEqual(review.participants);
  await reviewPage.reload();
  await expectScreen(reviewPage, reviewUrl, heading);
  await tab.click();
  await expect(roster.getByText(session.user.displayName, { exact: true })).toBeVisible();
});
