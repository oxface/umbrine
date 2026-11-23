import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schemas = components['schemas'];
export type CaseDetail = Schemas['ProbationCaseDetail'];
export type CaseSummary = Schemas['ProbationCaseSummary'];
export type CaseSetup = Schemas['ProbationCaseSetup'];
export type Preset = Schemas['ProbationPreset'];
export type PresetSettings = Schemas['ProbationPresetSettings'];
export type Plan = Schemas['ProbationPlan'];
export type Stage = Schemas['ProbationStage'];
export type Member = Schemas['ProbationMember'];
export type Outcome = Schemas['ProbationOutcome'];
type Version = CaseDetail['version'];

const probation = '/api/organizations/{organizationSlug}/personnel/probation';
const path = (organizationSlug: string, id: string) => ({ path: { organizationSlug, id } });

export const probationApi = {
  cases: (organizationSlug: string) =>
    client.GET(`${probation}/cases`, { params: parameters(organizationSlug) }),
  getCase: (organizationSlug: string, id: string) =>
    client.GET(`${probation}/cases/{id}`, { params: path(organizationSlug, id) }),
  presets: (organizationSlug: string) =>
    client.GET(`${probation}/presets`, { params: parameters(organizationSlug) }),
  subjects: (organizationSlug: string) =>
    client.GET(`${probation}/subjects`, { params: parameters(organizationSlug) }),
  members: (organizationSlug: string) =>
    client.GET(`${probation}/members`, { params: parameters(organizationSlug) }),
  profiles: (organizationSlug: string, search: string) =>
    client.GET(`${probation}/profiles`, {
      params: { ...parameters(organizationSlug), query: { search } },
    }),
  createPreset: (organizationSlug: string, body: PresetSettings) =>
    client.POST(`${probation}/presets`, { params: parameters(organizationSlug), body }),
  savePreset: (organizationSlug: string, id: string, body: Schemas['SaveProbationPreset']) =>
    client.PUT(`${probation}/presets/{id}`, { params: path(organizationSlug, id), body }),
  applyPreset: (organizationSlug: string, body: Schemas['ApplyProbationPreset']) =>
    client.POST(`${probation}/cases`, { params: parameters(organizationSlug), body }),
  saveSetup: (organizationSlug: string, id: string, body: Schemas['SaveProbationSetup']) =>
    client.PUT(`${probation}/cases/{id}/setup`, { params: path(organizationSlug, id), body }),
  prepareReview: (organizationSlug: string, id: string, expectedVersion: Version) =>
    client.POST(`${probation}/cases/{id}/review`, {
      params: path(organizationSlug, id),
      body: { expectedVersion },
    }),
  contribute: (organizationSlug: string, id: string, body: Schemas['ContributeToProbation']) =>
    client.POST(`${probation}/cases/{id}/contributions`, {
      params: path(organizationSlug, id),
      body,
    }),
  extend: (organizationSlug: string, id: string, body: Schemas['ExtendProbation']) =>
    client.POST(`${probation}/cases/{id}/extension`, {
      params: path(organizationSlug, id),
      body,
    }),
  cancel: (organizationSlug: string, id: string, body: Schemas['CancelProbation']) =>
    client.POST(`${probation}/cases/{id}/cancellation`, {
      params: path(organizationSlug, id),
      body,
    }),
  decide: (organizationSlug: string, id: string, body: Schemas['DecideProbation']) =>
    client.POST(`${probation}/cases/{id}/outcome`, { params: path(organizationSlug, id), body }),
};
