import type { components } from '../../../packages/api-client/src/generated/api';
import { expect, type Page } from '../fixtures';
import { chooseOption } from '../readiness';

type Schema = components['schemas'];

export async function session(page: Page) {
  const response = await page.request.get('/api/session');
  await expect(response).toBeOK();

  return (await response.json()) as Schema['SessionResponse'];
}

export async function linkEmployee(
  owner: Page,
  organizationApi: string,
  headers: Record<string, string>,
  userId: string,
  displayName = 'Riley Chen',
) {
  const peopleApi = `${organizationApi}/personnel/people`;
  const draft = await owner.request.post(peopleApi, {
    headers,
    data: { displayName, contactEmail: null },
  });
  await expect(draft).toBeOK();
  const person = (await draft.json()) as Schema['PersonDetail'];
  const personApi = `${peopleApi}/${person.slug}`;
  const applied = await owner.request.post(`${personApi}/apply`, {
    headers,
    data: { expectedVersion: person.version },
  });
  await expect(applied).toBeOK();
  const profile = (await applied.json()) as Schema['PersonDetail'];
  await expect(
    await owner.request.put(`${personApi}/account`, {
      headers,
      data: { userId, expectedVersion: profile.version },
    }),
  ).toBeOK();
  return profile;
}

export async function chooseLeaveOption(page: Page, field: string, option: string) {
  const trigger = page.getByRole('dialog').getByRole('combobox', { name: field, exact: true });
  await trigger.click();
  await chooseOption(trigger, page.getByRole('option', { name: option, exact: true }));
}
