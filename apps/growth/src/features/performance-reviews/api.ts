import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type Review = Schema['PerformanceReviewDetail'];
export type ReviewSummary = Schema['PerformanceReviewSummary'];
export type Preparation = Schema['ReviewPreparation'];
export type Content = Schema['ReviewContributionContent'];
export type Finding = Schema['ReviewSkillFinding'];
export type Scope = Schema['ReviewSkillScope'];
export type Participant = Schema['ReviewParticipant'];
export type ReviewPerson = Schema['ReviewPerson'];
export type MeetingRoster = Schema['ReviewMeetingAttendees'];
const root = '/api/organizations/{organizationSlug}/growth/performance-reviews' as const;
const params = (organizationSlug: string, id: string) => ({ path: { organizationSlug, id } });
export const performanceApi = {
  meetingAttendees: (organizationSlug: string, id: string) =>
    client.GET(`${root}/{id}/meeting-attendees`, { params: params(organizationSlug, id) }),
  changeMeetingAttendees: (
    organizationSlug: string,
    id: string,
    body: Schema['ChangeReviewMeetingAttendees'],
  ) => client.PUT(`${root}/{id}/meeting-attendees`, { params: params(organizationSlug, id), body }),
  recordedWork: (organizationSlug: string, id: string) =>
    client.GET(`${root}/{id}/recorded-work`, { params: params(organizationSlug, id) }),
  applyExperienceProposals: (
    organizationSlug: string,
    id: string,
    body: Schema['ApplyReviewExperienceProposals'],
  ) =>
    client.POST(`${root}/{id}/experience-proposals`, {
      params: params(organizationSlug, id),
      body,
    }),
  prepareSelf: (
    organizationSlug: string,
    id: string,
    participantId: string,
    body: Schema['SubmitReviewContribution'],
  ) =>
    client.POST(`${root}/{id}/participants/{participantId}/prepare`, {
      params: { path: { organizationSlug, id, participantId } },
      body,
    }),
  profiles: (organizationSlug: string, search: string, pageIndex: number) =>
    client.GET(`${root}/framework/profiles`, {
      params: { path: { organizationSlug }, query: { search, pageIndex, pageSize: 25 } },
    }),
  profile: (organizationSlug: string, profileSlug: string, revision: number) =>
    client.GET(`${root}/framework/profiles/{profileSlug}/revisions/{revision}`, {
      params: { path: { organizationSlug, profileSlug, revision } },
    }),
  assessorCoverage: (organizationSlug: string, id: string) =>
    client.GET(
      '/api/organizations/{organizationSlug}/growth/performance-reviews/{id}/assessor-coverage',
      {
        params: { path: { organizationSlug, id } },
      },
    ),
  suggestions: (organizationSlug: string, id: string) =>
    client.GET(`${root}/{id}/suggestions`, { params: params(organizationSlug, id) }),
  responsibilities: (
    organizationSlug: string,
    id: string,
    body: Schema['ChangeReviewResponsibilities'],
  ) => client.POST(`${root}/{id}/responsibilities`, { params: params(organizationSlug, id), body }),
  addAssessor: (organizationSlug: string, id: string, body: Schema['AddReviewAssessor']) =>
    client.POST(`${root}/{id}/assessors`, { params: params(organizationSlug, id), body }),
  removeParticipant: (
    organizationSlug: string,
    id: string,
    body: Schema['RemoveReviewParticipant'],
  ) =>
    client.POST(`${root}/{id}/participants/remove`, {
      params: params(organizationSlug, id),
      body,
    }),
  changeScope: (organizationSlug: string, id: string, body: Schema['ChangeReviewScope']) =>
    client.POST(`${root}/{id}/scope`, { params: params(organizationSlug, id), body }),
  includeSources: (organizationSlug: string, id: string, expectedVersion: Review['version']) =>
    client.POST(`${root}/{id}/sources`, {
      params: params(organizationSlug, id),
      body: { expectedVersion },
    }),
  skills: (organizationSlug: string, search: string, pageIndex: number) =>
    client.GET(`${root}/framework/skills`, {
      params: { path: { organizationSlug }, query: { search, pageIndex, pageSize: 25 } },
    }),
  skill: (organizationSlug: string, skillSlug: string, revision: number) =>
    client.GET(`${root}/framework/skills/{skillSlug}/revisions/{revision}`, {
      params: { path: { organizationSlug, skillSlug, revision } },
    }),
  list: (organizationSlug: string, pageIndex: number, pageSize: number) =>
    client.GET(root, { params: { path: { organizationSlug }, query: { pageIndex, pageSize } } }),
  subjects: (organizationSlug: string) =>
    client.GET(`${root}/subjects`, { params: { path: { organizationSlug } } }),
  candidates: (organizationSlug: string) =>
    client.GET(`${root}/candidates`, { params: { path: { organizationSlug } } }),
  create: (organizationSlug: string, personSlug: string) =>
    client.POST(root, { params: { path: { organizationSlug } }, body: { personSlug } }),
  get: (organizationSlug: string, id: string) =>
    client.GET(`${root}/{id}`, { params: params(organizationSlug, id) }),
  savePreparation: (organizationSlug: string, id: string, body: Schema['SaveReviewPreparation']) =>
    client.PUT(`${root}/{id}/preparation`, { params: params(organizationSlug, id), body }),
  initiate: (organizationSlug: string, id: string, expectedVersion: Review['version']) =>
    client.POST(`${root}/{id}/initiate`, {
      params: params(organizationSlug, id),
      body: { expectedVersion },
    }),
  saveContribution: (
    organizationSlug: string,
    id: string,
    participantId: string,
    body: Schema['SaveReviewContribution'],
  ) =>
    client.PUT(`${root}/{id}/participants/{participantId}/draft`, {
      params: { path: { organizationSlug, id, participantId } },
      body,
    }),
  submitContribution: (
    organizationSlug: string,
    id: string,
    participantId: string,
    body: Schema['SubmitReviewContribution'],
  ) =>
    client.POST(`${root}/{id}/participants/{participantId}/submit`, {
      params: { path: { organizationSlug, id, participantId } },
      body,
    }),
  saveConsolidation: (
    organizationSlug: string,
    id: string,
    body: Schema['SaveReviewConsolidation'],
  ) => client.PUT(`${root}/{id}/consolidation`, { params: params(organizationSlug, id), body }),
  submitConsolidation: (
    organizationSlug: string,
    id: string,
    body: Schema['SubmitReviewConsolidation'],
  ) =>
    client.POST(`${root}/{id}/consolidation/submit`, {
      params: params(organizationSlug, id),
      body,
    }),
  decide: (organizationSlug: string, id: string, body: Schema['DecidePerformanceReview']) =>
    client.POST(`${root}/{id}/decision`, { params: params(organizationSlug, id), body }),
  returnWork: (organizationSlug: string, id: string, body: Schema['ReturnReviewWork']) =>
    client.POST(`${root}/{id}/returns`, { params: params(organizationSlug, id), body }),
  replaceParticipant: (
    organizationSlug: string,
    id: string,
    body: Schema['ReplaceReviewParticipant'],
  ) =>
    client.POST(`${root}/{id}/participants/replace`, {
      params: params(organizationSlug, id),
      body,
    }),
  cancel: (organizationSlug: string, id: string, body: Schema['CancelPerformanceReview']) =>
    client.POST(`${root}/{id}/cancel`, { params: params(organizationSlug, id), body }),
};
