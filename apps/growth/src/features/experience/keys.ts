// The single builder for every experience query key. Own and person scopes differ in the segment
// after the organization ('own' versus 'person'), and a person's slug occupies its own segment,
// so no slug (including 'own' or 'policy') can address another scope's cache entries.
export type ExperienceScopeKey =
  | readonly ['growth-experience', string, string, 'own']
  | readonly ['growth-experience', string, string, 'person', string];

export const experienceKeys = {
  all: (userId: string, organizationSlug: string) =>
    ['growth-experience', userId, organizationSlug] as const,
  policy: (userId: string, organizationSlug: string) =>
    [...experienceKeys.all(userId, organizationSlug), 'policy'] as const,
  scope: (userId: string, organizationSlug: string, personSlug?: string): ExperienceScopeKey =>
    personSlug
      ? ['growth-experience', userId, organizationSlug, 'person', personSlug]
      : ['growth-experience', userId, organizationSlug, 'own'],
  workspace: (userId: string, organizationSlug: string, personSlug?: string) =>
    [...experienceKeys.scope(userId, organizationSlug, personSlug), 'workspace'] as const,
  list: (userId: string, organizationSlug: string, personSlug?: string) =>
    [...experienceKeys.scope(userId, organizationSlug, personSlug), 'list'] as const,
  record: (userId: string, organizationSlug: string, personSlug: string | undefined, id: string) =>
    [...experienceKeys.scope(userId, organizationSlug, personSlug), 'record', id] as const,
  history: (userId: string, organizationSlug: string, personSlug: string | undefined, id: string) =>
    [...experienceKeys.record(userId, organizationSlug, personSlug, id), 'history'] as const,
  historyEntry: (
    userId: string,
    organizationSlug: string,
    personSlug: string | undefined,
    id: string,
    entryId: string,
  ) =>
    [
      ...experienceKeys.history(userId, organizationSlug, personSlug, id),
      'entry',
      entryId,
    ] as const,
};
