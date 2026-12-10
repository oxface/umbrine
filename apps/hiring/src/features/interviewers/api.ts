import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type InterviewerExpertise = components['schemas']['InterviewerExpertiseDetail'];
export type Qualification = components['schemas']['InterviewerQualification'];
export type PoolMember = components['schemas']['OpeningInterviewerMember'];
export type InterviewerPool = components['schemas']['OpeningInterviewerPoolDetail'];
export type CriterionCoverage = components['schemas']['OpeningCriterionCoverage'];
export type RegistryCandidate = components['schemas']['InterviewerRegistrationCandidate'];
export type OpeningCandidate = components['schemas']['InterviewerCandidate'];
type Page = { pageIndex: number; pageSize: number; search?: string };
const poolPath = (organizationSlug: string, openingSlug: string) => ({
  path: { organizationSlug, openingSlug },
});
const personPath = (organizationSlug: string, personSlug: string) => ({
  path: { organizationSlug, personSlug },
});
export const interviewersApi = {
  list: (organizationSlug: string, query: Page & { state?: string; descending?: boolean }) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/interviewers', {
      params: { ...parameters(organizationSlug), query },
    }),
  registrationCandidates: (organizationSlug: string, query: Page) =>
    client.GET(
      '/api/organizations/{organizationSlug}/hiring/interviewers/registration-candidates',
      { params: { ...parameters(organizationSlug), query } },
    ),
  register: (organizationSlug: string, personId: string) =>
    client.POST('/api/organizations/{organizationSlug}/hiring/interviewers', {
      params: parameters(organizationSlug),
      body: { personId },
    }),
  getPool: (organizationSlug: string, openingSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/interviewers', {
      params: poolPath(organizationSlug, openingSlug),
    }),
  savePool: (
    organizationSlug: string,
    openingSlug: string,
    body: components['schemas']['SaveOpeningInterviewerPool'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/interviewers', {
      params: poolPath(organizationSlug, openingSlug),
      body,
    }),
  registerForOpening: (
    organizationSlug: string,
    openingSlug: string,
    body: components['schemas']['RegisterOpeningInterviewers'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/interviewers/registrations',
      { params: poolPath(organizationSlug, openingSlug), body },
    ),
  candidates: (organizationSlug: string, openingSlug: string, query: Page) =>
    client.GET(
      '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/interviewer-candidates',
      { params: { ...poolPath(organizationSlug, openingSlug), query } },
    ),
  getExpertise: (organizationSlug: string, personSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/interviewers/{personSlug}', {
      params: personPath(organizationSlug, personSlug),
    }),
  saveExpertise: (
    organizationSlug: string,
    personSlug: string,
    body: components['schemas']['SaveInterviewerExpertise'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/hiring/interviewers/{personSlug}', {
      params: personPath(organizationSlug, personSlug),
      body,
    }),
  source: (organizationSlug: string, criterionSlug: string, revision: number | string) =>
    client.GET(
      '/api/organizations/{organizationSlug}/hiring/interviewers/qualification-source/{criterionSlug}/{revision}',
      { params: { path: { organizationSlug, criterionSlug, revision: Number(revision) } } },
    ),
  history: (organizationSlug: string, personSlug: string, query: Page) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/interviewers/{personSlug}/history', {
      params: { ...personPath(organizationSlug, personSlug), query },
    }),
};
