import { client, parameters, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type Review = Schema['ObjectiveReviewDetail'];
export type ReviewStatus = Schema['ObjectiveReviewStatus'];
export type FindingDraft = Schema['ObjectiveFindingDraft'];
export type ClaimDecision = Schema['ObjectiveClaimDecision'];
export type ReviewSummary = Schema['ObjectiveReviewSummary'];
export type Coordination = Schema['ObjectiveCoordinationSummary'];
const root = '/api/organizations/{organizationSlug}/growth' as const;
const own = `${root}/me/roadmap/objectives/{objectiveSlug}/review` as const;
const assigned = `${root}/objective-reviews` as const;
const subject = (organizationSlug: string, objectiveSlug: string) => ({
  path: { organizationSlug, objectiveSlug },
});
export const reviewApi = {
  assignmentHistory: (
    organizationSlug: string,
    personSlug: string,
    objectiveSlug: string,
    pageIndex: number,
    pageSize: number,
  ) =>
    unwrap(
      client.GET(`${root}/mentoring/{personSlug}/objectives/{objectiveSlug}/approver-history`, {
        params: {
          path: { organizationSlug, personSlug, objectiveSlug },
          query: { pageIndex, pageSize },
        },
      }),
    ),
  mine: (organizationSlug: string, objectiveSlug: string) =>
    unwrap(client.GET(own, { params: subject(organizationSlug, objectiveSlug) })),
  shared: (organizationSlug: string, personSlug: string, objectiveSlug: string) =>
    unwrap(
      client.GET(`${root}/shared-roadmaps/{personSlug}/objectives/{objectiveSlug}/review`, {
        params: { path: { organizationSlug, personSlug, objectiveSlug } },
      }),
    ),
  assigned: (organizationSlug: string, objectiveSlug: string) =>
    unwrap(
      client.GET(`${assigned}/{objectiveSlug}`, {
        params: subject(organizationSlug, objectiveSlug),
      }),
    ),
  work: (
    organizationSlug: string,
    query: { pageIndex: number; pageSize: number; search?: string },
  ) =>
    unwrap(
      client.GET(`${root}/me/objective-review-work`, {
        params: { ...parameters(organizationSlug), query },
      }),
    ),
  request: (
    organizationSlug: string,
    objectiveSlug: string,
    body: Schema['RequestObjectiveAgreement'],
  ) =>
    unwrap(
      client.POST(`${own}/agreement`, { params: subject(organizationSlug, objectiveSlug), body }),
    ),
  saveDraft: (
    organizationSlug: string,
    objectiveSlug: string,
    body: Schema['SaveObjectiveClaimDraft'],
  ) =>
    unwrap(
      client.PUT(`${own}/claim-draft`, { params: subject(organizationSlug, objectiveSlug), body }),
    ),
  submit: (organizationSlug: string, objectiveSlug: string, body: Schema['SubmitObjectiveClaim']) =>
    unwrap(
      client.POST(`${own}/claims`, { params: subject(organizationSlug, objectiveSlug), body }),
    ),
  agree: (
    organizationSlug: string,
    objectiveSlug: string,
    body: Schema['DecideObjectiveAgreement'],
  ) =>
    unwrap(
      client.POST(`${assigned}/{objectiveSlug}/agreement-decision`, {
        params: subject(organizationSlug, objectiveSlug),
        body,
      }),
    ),
  decide: (organizationSlug: string, objectiveSlug: string, body: Schema['DecideObjectiveClaim']) =>
    unwrap(
      client.POST(`${assigned}/{objectiveSlug}/claim-decision`, {
        params: subject(organizationSlug, objectiveSlug),
        body,
      }),
    ),
  skill: (
    organizationSlug: string,
    objectiveSlug: string,
    skillSlug: string,
    revision: string | number,
  ) =>
    unwrap(
      client.GET(`${assigned}/{objectiveSlug}/skills/{skillSlug}/revisions/{revision}`, {
        params: {
          path: { organizationSlug, objectiveSlug, skillSlug, revision: Number(revision) },
        },
      }),
    ),
  history: (organizationSlug: string, objectiveSlug: string, pageIndex: number, pageSize: number) =>
    unwrap(
      client.GET(`${assigned}/{objectiveSlug}/history`, {
        params: { ...subject(organizationSlug, objectiveSlug), query: { pageIndex, pageSize } },
      }),
    ),
  assignments: (
    organizationSlug: string,
    personSlug: string,
    pageIndex: number,
    pageSize: number,
  ) =>
    unwrap(
      client.GET(`${root}/mentoring/{personSlug}/objectives`, {
        params: { path: { organizationSlug, personSlug }, query: { pageIndex, pageSize } },
      }),
    ),
  assign: (
    organizationSlug: string,
    personSlug: string,
    objectiveSlug: string,
    body: Schema['ChangeObjectiveApprover'],
  ) =>
    unwrap(
      client.PUT(`${root}/mentoring/{personSlug}/objectives/{objectiveSlug}/approver`, {
        params: { path: { organizationSlug, personSlug, objectiveSlug } },
        body,
      }),
    ),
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
