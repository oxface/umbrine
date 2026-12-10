import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type Skill = components['schemas']['SkillDetail'];
export type SkillContent = components['schemas']['SkillDraft'];
export type Profile = components['schemas']['TargetProfileDetail'];
export type ProfileContent = components['schemas']['TargetProfileDraft'];
export type ProfileRequirementDetail = components['schemas']['ProfileRequirementDetail'];
export type Tag = components['schemas']['SkillTag'];
export type Summary = components['schemas']['SkillSummary'];
export type PageQuery = {
  pageIndex: number;
  pageSize: number;
  search?: string;
  state?: string;
  tagIds?: string[];
  sort?: string;
  descending?: boolean;
};
const skillPath = (organizationSlug: string, skillSlug: string) => ({
  path: { organizationSlug, skillSlug },
});
const profilePath = (organizationSlug: string, profileSlug: string) => ({
  path: { organizationSlug, profileSlug },
});
export const api = {
  skills: (organizationSlug: string, query: PageQuery) =>
    client.GET('/api/organizations/{organizationSlug}/growth/skills', {
      params: { ...parameters(organizationSlug), query },
    }),
  skill: (organizationSlug: string, skillSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/growth/skills/{skillSlug}', {
      params: skillPath(organizationSlug, skillSlug),
    }),
  skillRevision: (organizationSlug: string, skillSlug: string, number: number) =>
    client.GET(
      '/api/organizations/{organizationSlug}/growth/skills/{skillSlug}/revisions/{number}',
      { params: { path: { organizationSlug, skillSlug, number } } },
    ),
  createSkill: (organizationSlug: string) =>
    client.POST('/api/organizations/{organizationSlug}/growth/skills', {
      params: parameters(organizationSlug),
    }),
  saveSkill: (
    organizationSlug: string,
    skillSlug: string,
    content: SkillContent,
    expectedVersion: Skill['version'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/growth/skills/{skillSlug}/draft', {
      params: skillPath(organizationSlug, skillSlug),
      body: { content, expectedVersion },
    }),
  publishSkill: (organizationSlug: string, skillSlug: string, expectedVersion: Skill['version']) =>
    client.POST('/api/organizations/{organizationSlug}/growth/skills/{skillSlug}/publish', {
      params: skillPath(organizationSlug, skillSlug),
      body: { expectedVersion },
    }),
  reviseSkill: (organizationSlug: string, skillSlug: string, expectedVersion: Skill['version']) =>
    client.POST('/api/organizations/{organizationSlug}/growth/skills/{skillSlug}/revise', {
      params: skillPath(organizationSlug, skillSlug),
      body: { expectedVersion },
    }),
  archiveSkill: (organizationSlug: string, skillSlug: string, expectedVersion: Skill['version']) =>
    client.POST('/api/organizations/{organizationSlug}/growth/skills/{skillSlug}/archive', {
      params: skillPath(organizationSlug, skillSlug),
      body: { expectedVersion },
    }),
  restoreSkill: (organizationSlug: string, skillSlug: string, expectedVersion: Skill['version']) =>
    client.POST('/api/organizations/{organizationSlug}/growth/skills/{skillSlug}/restore', {
      params: skillPath(organizationSlug, skillSlug),
      body: { expectedVersion },
    }),
  deleteSkill: (organizationSlug: string, skillSlug: string, expectedVersion: Skill['version']) =>
    client.DELETE('/api/organizations/{organizationSlug}/growth/skills/{skillSlug}', {
      params: { ...skillPath(organizationSlug, skillSlug), query: { expectedVersion } },
    }),
  skillHistory: (
    organizationSlug: string,
    skillSlug: string,
    pageIndex: number,
    pageSize: number,
  ) =>
    client.GET('/api/organizations/{organizationSlug}/growth/skills/{skillSlug}/history', {
      params: { ...skillPath(organizationSlug, skillSlug), query: { pageIndex, pageSize } },
    }),
  skillHistoryEntry: (organizationSlug: string, skillSlug: string, entryId: string) =>
    client.GET(
      '/api/organizations/{organizationSlug}/growth/skills/{skillSlug}/history/{entryId}',
      {
        params: { path: { organizationSlug, skillSlug, entryId } },
      },
    ),
  setSkillTags: (
    organizationSlug: string,
    skillSlug: string,
    tagIds: string[],
    expectedVersion: Skill['version'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/growth/skills/{skillSlug}/tags', {
      params: skillPath(organizationSlug, skillSlug),
      body: { tagIds, expectedVersion },
    }),
  tags: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/growth/tags', {
      params: parameters(organizationSlug),
    }),
  createTag: (organizationSlug: string, name: string, group: string) =>
    client.POST('/api/organizations/{organizationSlug}/growth/tags', {
      params: parameters(organizationSlug),
      body: { name, group },
    }),
  saveTag: (organizationSlug: string, tag: Tag) =>
    client.PUT('/api/organizations/{organizationSlug}/growth/tags/{id}', {
      params: { path: { organizationSlug, id: tag.id } },
      body: { name: tag.name, group: tag.group, expectedVersion: tag.version },
    }),
  deleteTag: (organizationSlug: string, tag: Tag) =>
    client.DELETE('/api/organizations/{organizationSlug}/growth/tags/{id}', {
      params: {
        path: { organizationSlug, id: tag.id },
        query: { expectedVersion: tag.version },
      },
    }),
  profiles: (organizationSlug: string, query: PageQuery) =>
    client.GET('/api/organizations/{organizationSlug}/growth/target-profiles', {
      params: { ...parameters(organizationSlug), query },
    }),
  profile: (organizationSlug: string, profileSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/growth/target-profiles/{profileSlug}', {
      params: profilePath(organizationSlug, profileSlug),
    }),
  profileRevision: (organizationSlug: string, profileSlug: string, number: number) =>
    client.GET(
      '/api/organizations/{organizationSlug}/growth/target-profiles/{profileSlug}/revisions/{number}',
      { params: { path: { organizationSlug, profileSlug, number } } },
    ),
  createProfile: (organizationSlug: string) =>
    client.POST('/api/organizations/{organizationSlug}/growth/target-profiles', {
      params: parameters(organizationSlug),
    }),
  saveProfile: (
    organizationSlug: string,
    profileSlug: string,
    content: ProfileContent,
    expectedVersion: Profile['version'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/growth/target-profiles/{profileSlug}/draft', {
      params: profilePath(organizationSlug, profileSlug),
      body: { content, expectedVersion },
    }),
  publishProfile: (
    organizationSlug: string,
    profileSlug: string,
    expectedVersion: Profile['version'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/growth/target-profiles/{profileSlug}/publish',
      { params: profilePath(organizationSlug, profileSlug), body: { expectedVersion } },
    ),
  reviseProfile: (
    organizationSlug: string,
    profileSlug: string,
    expectedVersion: Profile['version'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/growth/target-profiles/{profileSlug}/revise',
      { params: profilePath(organizationSlug, profileSlug), body: { expectedVersion } },
    ),
  profileHistory: (
    organizationSlug: string,
    profileSlug: string,
    pageIndex: number,
    pageSize: number,
  ) =>
    client.GET(
      '/api/organizations/{organizationSlug}/growth/target-profiles/{profileSlug}/history',
      {
        params: { ...profilePath(organizationSlug, profileSlug), query: { pageIndex, pageSize } },
      },
    ),
  profileHistoryEntry: (organizationSlug: string, profileSlug: string, entryId: string) =>
    client.GET(
      '/api/organizations/{organizationSlug}/growth/target-profiles/{profileSlug}/history/{entryId}',
      { params: { path: { organizationSlug, profileSlug, entryId } } },
    ),
};
