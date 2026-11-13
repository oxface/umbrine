import { client, parameters, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type Workspace = Schema['MyRoadmapWorkspace'];
export type RoadmapSummary = Schema['RoadmapSummary'];
export type Plan = Schema['RoadmapDetail'];
export type PlanContent = Schema['RoadmapPlan'];
export type Objective = Schema['RoadmapObjectiveDetail'];
export type ObjectiveContent = Schema['RoadmapObjectiveDraft'];
export type Requirement = Schema['ObjectiveRequirement'];
export type Baseline = Schema['RoadmapBaseline'];
export type ObjectiveState = Schema['RoadmapObjectiveState'];
export type HistoryEntry = Schema['GrowthHistoryEntry'];
const root = '/api/organizations/{organizationSlug}/growth/me/roadmap' as const;
const records = '/api/organizations/{organizationSlug}/growth/me/roadmaps' as const;
const record = `${records}/{roadmapId}` as const;
const objectives = `${root}/objectives` as const;
const objective = `${objectives}/{objectiveSlug}` as const;
const skills = `${root}/framework/skills` as const;
const profiles = `${root}/framework/target-profiles` as const;
const objectiveParameters = (organizationSlug: string, objectiveSlug: string) => ({
  path: { organizationSlug, objectiveSlug },
});
export const roadmapApi = {
  workspace: (organizationSlug: string, roadmapId?: string) =>
    roadmapId
      ? unwrap(client.GET(record, { params: { path: { organizationSlug, roadmapId } } }))
      : unwrap(client.GET(root, { params: parameters(organizationSlug) })),
  list: (organizationSlug: string, query: { pageIndex: number; pageSize: number }) =>
    unwrap(client.GET(records, { params: { ...parameters(organizationSlug), query } })),
  close: (organizationSlug: string, roadmap: Plan) =>
    unwrap(
      client.POST(`${record}/close`, {
        params: { path: { organizationSlug, roadmapId: roadmap.id } },
        body: { expectedVersion: roadmap.version },
      }),
    ),
  create: (organizationSlug: string) =>
    unwrap(client.POST(root, { params: parameters(organizationSlug) })),
  save: (
    organizationSlug: string,
    roadmapId: string,
    content: PlanContent,
    title: string,
    expectedVersion: Plan['version'],
  ) =>
    unwrap(
      client.PUT(record, {
        params: { path: { organizationSlug, roadmapId } },
        body: { content, expectedVersion, title },
      }),
    ),
  objectives: (
    organizationSlug: string,
    query: {
      pageIndex: number;
      pageSize: number;
      skillSlug?: string;
      state?: string;
      roadmapId?: string;
    },
  ) => unwrap(client.GET(objectives, { params: { ...parameters(organizationSlug), query } })),
  objective: (organizationSlug: string, objectiveSlug: string) =>
    unwrap(client.GET(objective, { params: objectiveParameters(organizationSlug, objectiveSlug) })),
  createObjective: (organizationSlug: string, roadmapId: string) =>
    unwrap(
      client.POST(`${record}/objectives`, { params: { path: { organizationSlug, roadmapId } } }),
    ),
  saveObjective: (
    organizationSlug: string,
    objectiveSlug: string,
    content: ObjectiveContent,
    expectedVersion: Objective['version'],
  ) =>
    unwrap(
      client.PUT(objective, {
        params: objectiveParameters(organizationSlug, objectiveSlug),
        body: { content, expectedVersion },
      }),
    ),
  start: (organizationSlug: string, record: Objective) =>
    unwrap(
      client.POST(`${objective}/start`, {
        params: objectiveParameters(organizationSlug, record.slug),
        body: { expectedVersion: record.version },
      }),
    ),
  complete: (organizationSlug: string, record: Objective, description: string) =>
    unwrap(
      client.POST(`${objective}/complete`, {
        params: objectiveParameters(organizationSlug, record.slug),
        body: { expectedVersion: record.version, description },
      }),
    ),
  reopen: (organizationSlug: string, record: Objective) =>
    unwrap(
      client.POST(`${objective}/reopen`, {
        params: objectiveParameters(organizationSlug, record.slug),
        body: { expectedVersion: record.version },
      }),
    ),
  cancel: (organizationSlug: string, record: Objective, reason: string) =>
    unwrap(
      client.POST(`${objective}/cancel`, {
        params: objectiveParameters(organizationSlug, record.slug),
        body: { expectedVersion: record.version, reason },
      }),
    ),
  skills: (organizationSlug: string, search = '', pageIndex = 0) =>
    unwrap(
      client.GET(skills, {
        params: { ...parameters(organizationSlug), query: { search, pageIndex, pageSize: 25 } },
      }),
    ),
  skillRevisions: (organizationSlug: string, skillSlug: string) =>
    unwrap(
      client.GET(`${skills}/{skillSlug}/revisions`, {
        params: { path: { organizationSlug, skillSlug } },
      }),
    ),
  profiles: (organizationSlug: string, search = '', pageIndex = 0) =>
    unwrap(
      client.GET(profiles, {
        params: { ...parameters(organizationSlug), query: { search, pageIndex, pageSize: 25 } },
      }),
    ),
  skill: (organizationSlug: string, skillSlug: string, revision: number | string) =>
    unwrap(
      client.GET(`${skills}/{skillSlug}/revisions/{revision}`, {
        params: { path: { organizationSlug, skillSlug, revision: Number(revision) } },
      }),
    ),
  profile: (organizationSlug: string, profileSlug: string, revision: number | string) =>
    unwrap(
      client.GET(`${profiles}/{profileSlug}/revisions/{revision}`, {
        params: { path: { organizationSlug, profileSlug, revision: Number(revision) } },
      }),
    ),
  history: (organizationSlug: string, pageIndex: number, pageSize: number, roadmapId?: string) =>
    unwrap(
      client.GET(`${root}/history`, {
        params: { ...parameters(organizationSlug), query: { pageIndex, pageSize, roadmapId } },
      }),
    ),
  objectiveHistory: (
    organizationSlug: string,
    objectiveSlug: string,
    pageIndex: number,
    pageSize: number,
  ) =>
    unwrap(
      client.GET(`${objective}/history`, {
        params: {
          ...objectiveParameters(organizationSlug, objectiveSlug),
          query: { pageIndex, pageSize },
        },
      }),
    ),
};
