import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type OnboardingCase = Schema['OnboardingCase'];
export type OnboardingWorkspace = Schema['OnboardingWorkspace'];
export type OnboardingActivityInput = Schema['OnboardingActivityInput'];
export type OnboardingActivityKind = Schema['OnboardingActivityKind'];
export type OnboardingPreset = Schema['OnboardingPreset'];
export type SaveOnboardingPreset = Schema['SaveOnboardingPreset'];

const person = '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/onboarding';
const presets = '/api/organizations/{organizationSlug}/personnel/onboarding/presets';
type Address = { organizationSlug: string; personSlug: string };

export const onboardingApi = {
  read: (path: Address) => client.GET(person, { params: { path } }),
  draft: (path: Address, body: Schema['CreateOnboardingDraft']) =>
    client.POST(person, { params: { path }, body }),
  revise: (path: Address, body: Schema['ReviseOnboardingDraft']) =>
    client.PUT(person, { params: { path }, body }),
  start: (path: Address, body: Schema['ChangeOnboardingState']) =>
    client.POST(`${person}/start`, { params: { path }, body }),
  close: (path: Address, body: Schema['ChangeOnboardingState']) =>
    client.POST(`${person}/close`, { params: { path }, body }),
  cancel: (path: Address, body: Schema['CancelOnboarding']) =>
    client.POST(`${person}/cancel`, { params: { path }, body }),
  presets: (organizationSlug: string) =>
    client.GET(presets, { params: parameters(organizationSlug) }),
  createPreset: (organizationSlug: string, body: SaveOnboardingPreset) =>
    client.POST(presets, { params: parameters(organizationSlug), body }),
  revisePreset: (organizationSlug: string, id: string, body: SaveOnboardingPreset) =>
    client.PUT(`${presets}/{id}`, { params: { path: { organizationSlug, id } }, body }),
};
