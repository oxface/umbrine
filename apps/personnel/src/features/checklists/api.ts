import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type ChecklistCase = Schema['ChecklistCase'];
export type ChecklistWorkspace = Schema['ChecklistWorkspace'];
export type ChecklistActivityInput = Schema['ChecklistActivityInput'];
export type ChecklistPreset = Schema['ChecklistPreset'];
export type SaveChecklistPreset = Schema['SaveChecklistPreset'];

export type ChecklistProcess = 'onboarding' | 'offboarding';
export type ChecklistAddress = { organizationSlug: string; personSlug: string; periodId?: string };
const onboarding = '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/onboarding';
const offboarding =
  '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/employment/{periodId}/offboarding';

export function checklistApi(address: ChecklistAddress) {
  const { periodId, ...person } = address;
  if (periodId) {
    const params = { path: { ...person, periodId } };
    return {
      read: () => client.GET(offboarding, { params }),
      draft: (body: Schema['CreateChecklistDraft']) => client.POST(offboarding, { params, body }),
      revise: (body: Schema['ReviseChecklistDraft']) => client.PUT(offboarding, { params, body }),
      start: (body: Schema['ChangeChecklistState']) =>
        client.POST(`${offboarding}/start`, { params, body }),
      close: (body: Schema['ChangeChecklistState']) =>
        client.POST(`${offboarding}/close`, { params, body }),
      cancel: (body: Schema['CancelChecklist']) =>
        client.POST(`${offboarding}/cancel`, { params, body }),
    };
  }

  const params = { path: person };
  return {
    read: () => client.GET(onboarding, { params }),
    draft: (body: Schema['CreateChecklistDraft']) => client.POST(onboarding, { params, body }),
    revise: (body: Schema['ReviseChecklistDraft']) => client.PUT(onboarding, { params, body }),
    start: (body: Schema['ChangeChecklistState']) =>
      client.POST(`${onboarding}/start`, { params, body }),
    close: (body: Schema['ChangeChecklistState']) =>
      client.POST(`${onboarding}/close`, { params, body }),
    cancel: (body: Schema['CancelChecklist']) =>
      client.POST(`${onboarding}/cancel`, { params, body }),
  };
}

export function checklistPresetApi(organizationSlug: string, process: ChecklistProcess) {
  const route =
    process === 'offboarding'
      ? '/api/organizations/{organizationSlug}/personnel/offboarding/presets'
      : '/api/organizations/{organizationSlug}/personnel/onboarding/presets';
  return {
    read: () => client.GET(route, { params: parameters(organizationSlug) }),
    create: (body: SaveChecklistPreset) =>
      client.POST(route, { params: parameters(organizationSlug), body }),
    revise: (id: string, body: SaveChecklistPreset) =>
      client.PUT(`${route}/{id}`, { params: { path: { organizationSlug, id } }, body }),
  };
}
