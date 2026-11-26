import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];

export type ExpertScheduleContext = Schema['ExpertScheduleContext'];
export type ExpertCriteria = Schema['ExpertCriteria'];
export type ExpertCandidate = Schema['ExpertCandidate'];
export type ExpertRequest = Schema['ExpertRequestDetail'];
export type ExpertRequestSummary = Schema['ExpertRequestSummary'];
export type ExpertInvitation = Schema['ExpertInvitationSummary'];
export type SendExpertRequest = Schema['SendExpertRequest'];
export type PublishExpertOpportunity = Schema['PublishExpertOpportunity'];
export type ExpertOpportunityReview = Schema['ExpertOpportunityReview'];

export const expertsApi = {
  requests: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/expert-requests', {
      params: parameters(organizationSlug),
    }),
  request: (organizationSlug: string, id: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/expert-requests/{id}', {
      params: { path: { organizationSlug, id } },
    }),
  candidates: (organizationSlug: string, search: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/expert-requests/candidates', {
      params: { ...parameters(organizationSlug), query: { search } },
    }),
  matches: (organizationSlug: string, criteria: ExpertCriteria) =>
    client.GET('/api/organizations/{organizationSlug}/projects/expert-requests/matches', {
      params: {
        ...parameters(organizationSlug),
        query: {
          technologies: criteria.technologies.join(','),
          deploymentContext: criteria.deploymentContext ?? undefined,
          preferredProvider: criteria.preferredProvider ?? undefined,
        },
      },
    }),
  scheduleContext: (
    organizationSlug: string,
    personIds: string[],
    startsOn: string,
    endsOn: string,
  ) =>
    client.GET('/api/organizations/{organizationSlug}/projects/expert-requests/schedule-context', {
      params: { ...parameters(organizationSlug), query: { personIds, startsOn, endsOn } },
    }),
  technologySuggestions: (organizationSlug: string, technologies: string[]) =>
    client.GET(
      '/api/organizations/{organizationSlug}/projects/expert-requests/technology-suggestions',
      {
        params: {
          ...parameters(organizationSlug),
          query: { technologies: technologies.join(',') },
        },
      },
    ),
  send: (organizationSlug: string, body: SendExpertRequest) =>
    client.POST('/api/organizations/{organizationSlug}/projects/expert-requests', {
      params: parameters(organizationSlug),
      body,
    }),
  publish: (organizationSlug: string, body: PublishExpertOpportunity) =>
    client.POST('/api/organizations/{organizationSlug}/projects/expert-requests/opportunities', {
      params: parameters(organizationSlug),
      body,
    }),
  selectInterest: (organizationSlug: string, id: string, interestId: string) =>
    client.POST(
      '/api/organizations/{organizationSlug}/projects/expert-requests/opportunities/{id}/interest/{interestId}/select',
      {
        params: { path: { organizationSlug, id, interestId } },
      },
    ),
  closeOpportunity: (organizationSlug: string, id: string) =>
    client.POST(
      '/api/organizations/{organizationSlug}/projects/expert-requests/opportunities/{id}/close',
      {
        params: { path: { organizationSlug, id } },
      },
    ),
  cancel: (organizationSlug: string, id: string) =>
    client.POST('/api/organizations/{organizationSlug}/projects/expert-requests/{id}/cancel', {
      params: { path: { organizationSlug, id } },
    }),
  assign: (organizationSlug: string, id: string, invitationId: string, projectId: string) =>
    client.POST(
      '/api/organizations/{organizationSlug}/projects/expert-requests/{id}/invitations/{invitationId}/assignment',
      {
        params: { path: { organizationSlug, id, invitationId } },
        body: { projectId },
      },
    ),
};
