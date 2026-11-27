import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type Capability = Schema['AssessorCapability'];
export type CapabilityKind = Schema['AssessorCapabilityKind'];
export type AssessorEvidenceChoice = Schema['AssessorEvidenceChoice'];
export type AssessorEvidenceSummary = Schema['AssessorEvidenceSummary'];
export type CapabilityProfile = Schema['MyAssessorCapabilities'];

const path = '/api/organizations/{organizationSlug}/growth/me/assessor-capabilities' as const;

export const capabilityApi = {
  own: (organizationSlug: string) => client.GET(path, { params: parameters(organizationSlug) }),
  save: (organizationSlug: string, body: Schema['SaveAssessorCapabilities']) =>
    client.PUT(path, { params: parameters(organizationSlug), body }),
  evidenceOptions: (organizationSlug: string, search: string, pageIndex: number) =>
    client.GET(`${path}/evidence-options`, {
      params: { ...parameters(organizationSlug), query: { search, pageIndex } },
    }),
  options: (organizationSlug: string, kind: CapabilityKind, search: string, pageIndex: number) =>
    client.GET(`${path}/options`, {
      params: { ...parameters(organizationSlug), query: { kind, search, pageIndex } },
    }),
};
