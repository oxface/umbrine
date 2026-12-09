import { client, parameters } from '@umbrine/api-client';
import type { components, operations } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type ChecklistCase = Schema['ChecklistCase'];
export type ChecklistWorkspace = Schema['ChecklistWorkspace'];
export type ChecklistProbationWarning = Schema['ChecklistProbationWarning'];
export type ChecklistActivityInput = Schema['ChecklistActivityInput'];
export type ChecklistPreset = Schema['ChecklistPreset'];
export type SaveChecklistPreset = Schema['SaveChecklistPreset'];

export type ChecklistProcess = 'onboarding' | 'offboarding';
export type ChecklistAddress = {
  organizationSlug: string;
  personSlug: string;
  process: ChecklistProcess;
  periodId?: string;
};
const onboarding = '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/onboarding';
const offboarding =
  '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/employment/{periodId}/offboarding';

export function checklistApi(address: ChecklistAddress) {
  const { periodId, process, organizationSlug, personSlug } = address;
  const person = { organizationSlug, personSlug };
  if (process === 'offboarding') {
    if (!periodId) throw new Error('An offboarding employment period is required.');
    const params = { path: { ...person, periodId } };
    return {
      read: () => client.GET(offboarding, { params }),
      changeDate: (body: Schema['ChangeChecklistAnchor']) =>
        client.POST(`${offboarding}/date`, { params, body }),
      applyDeadlines: (body: Schema['ChangeChecklistState']) =>
        client.POST(`${offboarding}/deadlines/apply`, { params, body }),
      adjustDeadline: (body: Schema['AdjustChecklistDeadline']) =>
        client.POST(`${offboarding}/deadlines/adjust`, { params, body }),
      reassignActivity: (body: Schema['ReassignChecklistActivity']) =>
        client.POST(`${offboarding}/activities/reassign`, {
          params: {
            path: { organizationSlug, personSlug, periodId },
          } satisfies operations['ReassignActivityOffboarding']['parameters'],
          body,
        }),
      readAssistant: () => client.GET(`${offboarding}/draft-assistant`, { params }),
      sendInstruction: (body: Schema['DraftChecklistActivities']) =>
        client.POST(`${offboarding}/draft-assistant`, { params, body }),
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

  const params = { path: person, query: { periodId } };
  return {
    read: () => client.GET(onboarding, { params }),
    changeDate: (body: Schema['ChangeChecklistAnchor']) =>
      client.POST(`${onboarding}/date`, { params, body }),
    applyDeadlines: (body: Schema['ChangeChecklistState']) =>
      client.POST(`${onboarding}/deadlines/apply`, { params, body }),
    adjustDeadline: (body: Schema['AdjustChecklistDeadline']) =>
      client.POST(`${onboarding}/deadlines/adjust`, { params, body }),
    reassignActivity: (body: Schema['ReassignChecklistActivity']) =>
      client.POST(`${onboarding}/activities/reassign`, {
        params: {
          path: { organizationSlug, personSlug },
          query: { periodId },
        } satisfies operations['ReassignActivityOnboarding']['parameters'],
        body,
      }),
    readAssistant: () => client.GET(`${onboarding}/draft-assistant`, { params }),
    sendInstruction: (body: Schema['DraftChecklistActivities']) =>
      client.POST(`${onboarding}/draft-assistant`, { params, body }),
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
