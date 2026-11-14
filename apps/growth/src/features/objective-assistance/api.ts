import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type AssistanceKind = Schema['ObjectiveAssistanceKind'];
export type AssistanceField = Schema['ObjectiveAssistanceField'];
export type Conversation = Schema['ObjectiveAssistanceConversation'];
export type Proposal = Schema['ObjectiveAssistanceProposal'];
export type CoverageRequirement = Schema['ObjectiveCoverageRequirement'];
export type AppliedAssistance = Schema['AppliedObjectiveAssistance'];
export type AssistanceScope =
  { kind: 'own'; purpose: 'Objective' | 'Completion' } | { kind: 'assigned' };
const root = '/api/organizations/{organizationSlug}/growth' as const;
const own = `${root}/me/roadmap/objectives/{objectiveSlug}/assistance` as const;
const assigned = `${root}/objective-reviews/{objectiveSlug}/assistance` as const;
const subject = (organizationSlug: string, objectiveSlug: string) => ({
  path: { organizationSlug, objectiveSlug },
});
export const assistanceApi = {
  status: (organizationSlug: string, objectiveSlug: string, scope: AssistanceScope) => {
    return scope.kind === 'own'
      ? unwrap(
          client.GET(`${own}/status`, {
            params: { ...subject(organizationSlug, objectiveSlug), query: { kind: scope.purpose } },
          }),
        )
      : unwrap(
          client.GET(`${assigned}/status`, { params: subject(organizationSlug, objectiveSlug) }),
        );
  },
  latest: (organizationSlug: string, objectiveSlug: string, scope: AssistanceScope) => {
    return scope.kind === 'own'
      ? unwrap(
          client.GET(`${own}`, {
            params: { ...subject(organizationSlug, objectiveSlug), query: { kind: scope.purpose } },
          }),
        )
      : unwrap(client.GET(`${assigned}`, { params: subject(organizationSlug, objectiveSlug) }));
  },
  generate: (
    organizationSlug: string,
    objectiveSlug: string,
    scope: AssistanceScope,
    body: Schema['GenerateObjectiveAssistance'],
  ) => {
    return scope.kind === 'own'
      ? unwrap(
          client.POST(`${own}`, {
            params: { ...subject(organizationSlug, objectiveSlug), query: { kind: scope.purpose } },
            body,
          }),
        )
      : unwrap(
          client.POST(`${assigned}`, { params: subject(organizationSlug, objectiveSlug), body }),
        );
  },
  refine: (
    organizationSlug: string,
    objectiveSlug: string,
    scope: AssistanceScope,
    conversationId: string,
    body: Schema['RefineObjectiveAssistance'],
  ) => {
    return scope.kind === 'own'
      ? unwrap(
          client.POST(`${own}/{conversationId}/refine`, {
            params: { path: { organizationSlug, objectiveSlug, conversationId } },
            body,
          }),
        )
      : unwrap(
          client.POST(`${assigned}/{conversationId}/refine`, {
            params: { path: { organizationSlug, objectiveSlug, conversationId } },
            body,
          }),
        );
  },
  apply: (
    organizationSlug: string,
    objectiveSlug: string,
    scope: AssistanceScope,
    conversationId: string,
    body: Schema['ApplyObjectiveAssistance'],
  ) => {
    return scope.kind === 'own'
      ? unwrap(
          client.POST(`${own}/{conversationId}/apply`, {
            params: { path: { organizationSlug, objectiveSlug, conversationId } },
            body,
          }),
        )
      : unwrap(
          client.POST(`${assigned}/{conversationId}/apply`, {
            params: { path: { organizationSlug, objectiveSlug, conversationId } },
            body,
          }),
        );
  },
  discard: (
    organizationSlug: string,
    objectiveSlug: string,
    scope: AssistanceScope,
    conversationId: string,
    body: Schema['GrowthVersion'],
  ) => {
    return scope.kind === 'own'
      ? unwrap(
          client.POST(`${own}/{conversationId}/discard`, {
            params: { path: { organizationSlug, objectiveSlug, conversationId } },
            body,
          }),
        )
      : unwrap(
          client.POST(`${assigned}/{conversationId}/discard`, {
            params: { path: { organizationSlug, objectiveSlug, conversationId } },
            body,
          }),
        );
  },
  results: (
    organizationSlug: string,
    objectiveSlug: string,
    scope: AssistanceScope | { kind: 'shared'; personSlug: string },
  ) =>
    scope.kind === 'shared'
      ? unwrap(
          client.GET(
            `${root}/shared-roadmaps/{personSlug}/objectives/{objectiveSlug}/assistance/results`,
            { params: { path: { organizationSlug, objectiveSlug, personSlug: scope.personSlug } } },
          ),
        )
      : scope.kind === 'assigned'
        ? unwrap(
            client.GET(`${assigned}/results`, { params: subject(organizationSlug, objectiveSlug) }),
          )
        : unwrap(
            client.GET(`${own}/results`, { params: subject(organizationSlug, objectiveSlug) }),
          ),
};
