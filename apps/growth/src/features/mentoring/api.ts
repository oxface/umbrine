import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type ParticipantSet = Schema['RoadmapParticipantSet'];
export type Participant = Schema['RoadmapParticipant'];
export type ParticipantKind = Schema['RoadmapParticipantKind'];
export type MentoringSummary = Schema['MentoringSummary'];
export type SharedSummary = Schema['SharedRoadmapSummary'];
const coordination = '/api/organizations/{organizationSlug}/growth/mentoring' as const;
const shared = '/api/organizations/{organizationSlug}/growth/shared-roadmaps' as const;
const workspace = `${shared}/{personSlug}` as const;
const subject = (organizationSlug: string, personSlug: string) => ({
  path: { organizationSlug, personSlug },
});
type Page = { pageIndex: number; pageSize: number; search?: string };
export const mentoringApi = {
  list: (organizationSlug: string, query: Page) =>
    client.GET(coordination, { params: { ...parameters(organizationSlug), query } }),
  participants: (organizationSlug: string, personSlug: string) =>
    client.GET(`${coordination}/{personSlug}`, { params: subject(organizationSlug, personSlug) }),
  mine: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/growth/me/roadmap/participants', {
      params: parameters(organizationSlug),
    }),
  candidates: (organizationSlug: string, personSlug: string, search: string, pageIndex: number) =>
    client.GET(`${coordination}/{personSlug}/candidates`, {
      params: {
        ...subject(organizationSlug, personSlug),
        query: { pageIndex, pageSize: 25, search },
      },
    }),
  change: (
    organizationSlug: string,
    personSlug: string,
    body: Schema['ChangeRoadmapParticipant'],
  ) =>
    client.PUT(`${coordination}/{personSlug}/participants`, {
      params: subject(organizationSlug, personSlug),
      body,
    }),
  history: (organizationSlug: string, personSlug: string, pageIndex: number, pageSize: number) =>
    client.GET(`${coordination}/{personSlug}/history`, {
      params: { ...subject(organizationSlug, personSlug), query: { pageIndex, pageSize } },
    }),
  historyEntry: (organizationSlug: string, personSlug: string, entryId: string) =>
    client.GET(`${coordination}/{personSlug}/history/{entryId}`, {
      params: { path: { organizationSlug, personSlug, entryId } },
    }),
};
export const sharedRoadmapsApi = {
  list: (organizationSlug: string, query: Page) =>
    client.GET(shared, { params: { ...parameters(organizationSlug), query } }),
  workspace: (organizationSlug: string, personSlug: string, roadmapId?: string) =>
    roadmapId
      ? client.GET(`${workspace}/roadmaps/{roadmapId}`, {
          params: { path: { organizationSlug, personSlug, roadmapId } },
        })
      : client.GET(workspace, { params: subject(organizationSlug, personSlug) }),
  roadmaps: (
    organizationSlug: string,
    personSlug: string,
    query: { pageIndex: number; pageSize: number },
  ) =>
    client.GET(`${workspace}/roadmaps`, {
      params: { ...subject(organizationSlug, personSlug), query },
    }),
  objectives: (
    organizationSlug: string,
    personSlug: string,
    query: {
      pageIndex: number;
      pageSize: number;
      skillSlug?: string;
      state?: string;
      roadmapId?: string;
    },
  ) =>
    client.GET(`${workspace}/objectives`, {
      params: { ...subject(organizationSlug, personSlug), query },
    }),
  objective: (organizationSlug: string, personSlug: string, objectiveSlug: string) =>
    client.GET(`${workspace}/objectives/{objectiveSlug}`, {
      params: { path: { organizationSlug, personSlug, objectiveSlug } },
    }),
  history: (
    organizationSlug: string,
    personSlug: string,
    pageIndex: number,
    pageSize: number,
    roadmapId?: string,
  ) =>
    client.GET(`${workspace}/history`, {
      params: {
        ...subject(organizationSlug, personSlug),
        query: { pageIndex, pageSize, roadmapId },
      },
    }),
  historyEntry: (
    organizationSlug: string,
    personSlug: string,
    entryId: string,
    roadmapId?: string,
  ) =>
    client.GET(`${workspace}/history/{entryId}`, {
      params: { path: { organizationSlug, personSlug, entryId }, query: { roadmapId } },
    }),
  objectiveHistory: (
    organizationSlug: string,
    personSlug: string,
    objectiveSlug: string,
    pageIndex: number,
    pageSize: number,
  ) =>
    client.GET(`${workspace}/objectives/{objectiveSlug}/history`, {
      params: {
        path: { organizationSlug, personSlug, objectiveSlug },
        query: { pageIndex, pageSize },
      },
    }),
  objectiveHistoryEntry: (
    organizationSlug: string,
    personSlug: string,
    objectiveSlug: string,
    entryId: string,
  ) =>
    client.GET(`${workspace}/objectives/{objectiveSlug}/history/{entryId}`, {
      params: { path: { organizationSlug, personSlug, objectiveSlug, entryId } },
    }),
  skill: (
    organizationSlug: string,
    personSlug: string,
    skillSlug: string,
    revision: number | string,
  ) =>
    client.GET(`${workspace}/framework/skills/{skillSlug}/revisions/{revision}`, {
      params: { path: { organizationSlug, personSlug, skillSlug, revision: Number(revision) } },
    }),
  profile: (
    organizationSlug: string,
    personSlug: string,
    profileSlug: string,
    revision: number | string,
  ) =>
    client.GET(`${workspace}/framework/target-profiles/{profileSlug}/revisions/{revision}`, {
      params: { path: { organizationSlug, personSlug, profileSlug, revision: Number(revision) } },
    }),
};
