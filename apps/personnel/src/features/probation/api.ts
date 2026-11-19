import { client, parameters, unwrap } from '@umbrine/api-client';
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
    unwrap(client.GET(`${probation}/cases`, { params: parameters(organizationSlug) })),
  getCase: (organizationSlug: string, id: string) =>
    unwrap(client.GET(`${probation}/cases/{id}`, { params: path(organizationSlug, id) })),
  presets: (organizationSlug: string) =>
    unwrap(client.GET(`${probation}/presets`, { params: parameters(organizationSlug) })),
  subjects: (organizationSlug: string) =>
    unwrap(client.GET(`${probation}/subjects`, { params: parameters(organizationSlug) })),
  members: (organizationSlug: string) =>
    unwrap(client.GET(`${probation}/members`, { params: parameters(organizationSlug) })),
  profiles: (organizationSlug: string, search: string) =>
    unwrap(
      client.GET(`${probation}/profiles`, {
        params: { ...parameters(organizationSlug), query: { search } },
      }),
    ),
  createPreset: (organizationSlug: string, body: PresetSettings) =>
    unwrap(client.POST(`${probation}/presets`, { params: parameters(organizationSlug), body })),
  savePreset: (organizationSlug: string, id: string, body: Schemas['SaveProbationPreset']) =>
    unwrap(client.PUT(`${probation}/presets/{id}`, { params: path(organizationSlug, id), body })),
  applyPreset: (organizationSlug: string, body: Schemas['ApplyProbationPreset']) =>
    unwrap(client.POST(`${probation}/cases`, { params: parameters(organizationSlug), body })),
  saveSetup: (organizationSlug: string, id: string, body: Schemas['SaveProbationSetup']) =>
    unwrap(
      client.PUT(`${probation}/cases/{id}/setup`, { params: path(organizationSlug, id), body }),
    ),
  prepareReview: (organizationSlug: string, id: string, expectedVersion: Version) =>
    unwrap(
      client.POST(`${probation}/cases/{id}/review`, {
        params: path(organizationSlug, id),
        body: { expectedVersion },
      }),
    ),
  contribute: (organizationSlug: string, id: string, body: Schemas['ContributeToProbation']) =>
    unwrap(
      client.POST(`${probation}/cases/{id}/contributions`, {
        params: path(organizationSlug, id),
        body,
      }),
    ),
  extend: (organizationSlug: string, id: string, body: Schemas['ExtendProbation']) =>
    unwrap(
      client.POST(`${probation}/cases/{id}/extension`, {
        params: path(organizationSlug, id),
        body,
      }),
    ),
  cancel: (organizationSlug: string, id: string, body: Schemas['CancelProbation']) =>
    unwrap(
      client.POST(`${probation}/cases/{id}/cancellation`, {
        params: path(organizationSlug, id),
        body,
      }),
    ),
  decide: (organizationSlug: string, id: string, body: Schemas['DecideProbation']) =>
    unwrap(
      client.POST(`${probation}/cases/{id}/outcome`, { params: path(organizationSlug, id), body }),
    ),
};
