import { client, parameters, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type DraftTarget = Schema['GrowthDraftTarget'];
export type PlanningProposal = Schema['GrowthPlanningProposal'];
export type PlanningConversation = Schema['GrowthDraftConversation'];
export type PlanningApplication = Schema['GrowthDraftApplication'];
export type PlanningVersion = Schema['GenerateGrowthDraft']['expectedTargetVersion'];
const root = '/api/organizations/{organizationSlug}/growth/assistance/planning' as const;
const conversationParams = (organizationSlug: string, conversationId: string) => ({
  path: { organizationSlug, conversationId },
});
const query = (target: DraftTarget) => ({
  kind: target.kind,
  roadmapId: target.roadmapId ?? undefined,
  skillSlug: target.skillSlug ?? undefined,
});
export const planningApi = {
  status: (organizationSlug: string, target: DraftTarget) =>
    unwrap(
      client.GET(`${root}/status`, {
        params: { ...parameters(organizationSlug), query: query(target) },
      }),
    ),
  latest: (organizationSlug: string, target: DraftTarget) =>
    unwrap(
      client.GET(`${root}/latest`, {
        params: { ...parameters(organizationSlug), query: query(target) },
      }),
    ),
  generate: (organizationSlug: string, body: Schema['GenerateGrowthDraft']) =>
    unwrap(client.POST(root, { params: parameters(organizationSlug), body })),
  refine: (organizationSlug: string, id: string, body: Schema['RefineGrowthDraft']) =>
    unwrap(
      client.POST(`${root}/{conversationId}/refine`, {
        params: conversationParams(organizationSlug, id),
        body,
      }),
    ),
  apply: (organizationSlug: string, id: string, body: Schema['ApplyGrowthDraft']) =>
    unwrap(
      client.POST(`${root}/{conversationId}/apply`, {
        params: conversationParams(organizationSlug, id),
        body,
      }),
    ),
  discard: (
    organizationSlug: string,
    id: string,
    expectedVersion: PlanningConversation['version'],
  ) =>
    unwrap(
      client.POST(`${root}/{conversationId}/discard`, {
        params: conversationParams(organizationSlug, id),
        body: { expectedVersion },
      }),
    ),
};
