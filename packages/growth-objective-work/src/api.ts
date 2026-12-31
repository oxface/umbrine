import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type Objective = Schema['RoadmapObjectiveDetail'];
export type ObjectiveContent = Schema['RoadmapObjectiveDraft'];
export type Requirement = Schema['ObjectiveRequirement'];
export type Review = Schema['ObjectiveReviewDetail'];
export type ReviewStatus = Schema['ObjectiveReviewStatus'];
export type FindingDraft = Schema['ObjectiveFindingDraft'];
export type ClaimDecision = Schema['ObjectiveClaimDecision'];
export type ReviewSummary = Schema['ObjectiveReviewSummary'];
const root = '/api/organizations/{organizationSlug}/growth' as const;
const own = `${root}/me/roadmap/objectives/{objectiveSlug}/review` as const;
const assigned = `${root}/objective-reviews` as const;
const subject = (organizationSlug: string, objectiveSlug: string) => ({
  path: { organizationSlug, objectiveSlug },
});
export const reviewApi = {
  ownObjective: (organizationSlug: string, objectiveSlug: string) =>
    client.GET(`${root}/me/roadmap/objectives/{objectiveSlug}`, {
      params: subject(organizationSlug, objectiveSlug),
    }),
  mine: (organizationSlug: string, objectiveSlug: string) =>
    client.GET(own, { params: subject(organizationSlug, objectiveSlug) }),
  shared: (organizationSlug: string, personSlug: string, objectiveSlug: string) =>
    client.GET(`${root}/shared-roadmaps/{personSlug}/objectives/{objectiveSlug}/review`, {
      params: { path: { organizationSlug, personSlug, objectiveSlug } },
    }),
  assigned: (organizationSlug: string, objectiveSlug: string) =>
    client.GET(`${assigned}/{objectiveSlug}`, {
      params: subject(organizationSlug, objectiveSlug),
    }),
  work: (
    organizationSlug: string,
    query: { pageIndex: number; pageSize: number; search?: string },
  ) =>
    client.GET(`${root}/me/objective-review-work`, {
      params: { ...parameters(organizationSlug), query },
    }),
  request: (
    organizationSlug: string,
    objectiveSlug: string,
    body: Schema['RequestObjectiveAgreement'],
  ) => client.POST(`${own}/agreement`, { params: subject(organizationSlug, objectiveSlug), body }),
  requestCancellation: (
    organizationSlug: string,
    objectiveSlug: string,
    body: Schema['RequestObjectiveCancellation'],
  ) =>
    client.POST(`${own}/cancellation`, {
      params: subject(organizationSlug, objectiveSlug),
      body,
    }),
  withdrawCancellation: (
    organizationSlug: string,
    objectiveSlug: string,
    body: Schema['WithdrawObjectiveCancellation'],
  ) =>
    client.POST(`${own}/cancellation/withdraw`, {
      params: subject(organizationSlug, objectiveSlug),
      body,
    }),
  decideCancellation: (
    organizationSlug: string,
    objectiveSlug: string,
    body: Schema['DecideObjectiveCancellation'],
  ) =>
    client.POST(`${assigned}/{objectiveSlug}/cancellation-decision`, {
      params: subject(organizationSlug, objectiveSlug),
      body,
    }),
  saveDraft: (
    organizationSlug: string,
    objectiveSlug: string,
    body: Schema['SaveObjectiveClaimDraft'],
  ) => client.PUT(`${own}/claim-draft`, { params: subject(organizationSlug, objectiveSlug), body }),
  submit: (organizationSlug: string, objectiveSlug: string, body: Schema['SubmitObjectiveClaim']) =>
    client.POST(`${own}/claims`, { params: subject(organizationSlug, objectiveSlug), body }),
  agree: (
    organizationSlug: string,
    objectiveSlug: string,
    body: Schema['DecideObjectiveAgreement'],
  ) =>
    client.POST(`${assigned}/{objectiveSlug}/agreement-decision`, {
      params: subject(organizationSlug, objectiveSlug),
      body,
    }),
  decide: (organizationSlug: string, objectiveSlug: string, body: Schema['DecideObjectiveClaim']) =>
    client.POST(`${assigned}/{objectiveSlug}/claim-decision`, {
      params: subject(organizationSlug, objectiveSlug),
      body,
    }),
  skill: (
    organizationSlug: string,
    objectiveSlug: string,
    skillSlug: string,
    revision: string | number,
  ) =>
    client.GET(`${assigned}/{objectiveSlug}/skills/{skillSlug}/revisions/{revision}`, {
      params: {
        path: { organizationSlug, objectiveSlug, skillSlug, revision: Number(revision) },
      },
    }),
  history: (organizationSlug: string, objectiveSlug: string, pageIndex: number, pageSize: number) =>
    client.GET(`${assigned}/{objectiveSlug}/history`, {
      params: { ...subject(organizationSlug, objectiveSlug), query: { pageIndex, pageSize } },
    }),
  historyEntry: (organizationSlug: string, objectiveSlug: string, entryId: string) =>
    client.GET(`${assigned}/{objectiveSlug}/history/{entryId}`, {
      params: { path: { organizationSlug, objectiveSlug, entryId } },
    }),
};

export type ReviewScope =
  { kind: 'own' } | { kind: 'shared'; personSlug: string } | { kind: 'assigned' };
export const reviewKey = (
  userId: string,
  organizationSlug: string,
  objectiveSlug: string,
  scope: ReviewScope,
) =>
  scope.kind === 'shared'
    ? ['growth-shared', userId, organizationSlug, scope.personSlug, 'review', objectiveSlug]
    : scope.kind === 'assigned'
      ? ['growth-review', userId, organizationSlug, objectiveSlug, 'assessment']
      : ['growth-own-review', userId, organizationSlug, objectiveSlug];
