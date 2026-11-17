import { client, unwrap, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export { ApiError } from '@umbrine/api-client';
export type Person = components['schemas']['PersonDetail'];
export type Profile = components['schemas']['PersonProfile'];
const path = (organizationSlug: string, personSlug: string) => ({
  path: { organizationSlug, personSlug },
});
export const api = {
  organizations: () => unwrap(client.GET('/api/organizations')),
  permissions: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/permissions', {
        params: parameters(organizationSlug),
      }),
    ),
  people: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/personnel/people', {
        params: parameters(organizationSlug),
      }),
    ),
  create: (organizationSlug: string) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/personnel/people', {
        params: parameters(organizationSlug),
        body: { displayName: '', contactEmail: null },
      }),
    ),
  person: (organizationSlug: string, personSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/personnel/people/{personSlug}', {
        params: path(organizationSlug, personSlug),
      }),
    ),
  save: (
    organizationSlug: string,
    personSlug: string,
    profile: Profile,
    expectedVersion: Person['version'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/personnel/people/{personSlug}/draft', {
        params: path(organizationSlug, personSlug),
        body: { profile, expectedVersion },
      }),
    ),
  apply: (organizationSlug: string, personSlug: string, expectedVersion: Person['version']) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/personnel/people/{personSlug}/apply', {
        params: path(organizationSlug, personSlug),
        body: { expectedVersion },
      }),
    ),
  responsibleHrCandidates: (organizationSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/personnel/people/responsible-hr-candidates',
        { params: parameters(organizationSlug) },
      ),
    ),
  changeResponsibleHr: (
    organizationSlug: string,
    personSlug: string,
    body: components['schemas']['ChangeResponsibleHr'],
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/responsible-hr',
        { params: path(organizationSlug, personSlug), body },
      ),
    ),
  accountCandidates: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/personnel/people/account-link-candidates', {
        params: parameters(organizationSlug),
      }),
    ),
  linkAccount: (
    organizationSlug: string,
    personSlug: string,
    userId: string,
    expectedVersion: Person['version'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/personnel/people/{personSlug}/account', {
        params: path(organizationSlug, personSlug),
        body: { userId, expectedVersion },
      }),
    ),
  unlinkAccount: (
    organizationSlug: string,
    personSlug: string,
    reason: string,
    expectedVersion: Person['version'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/account/unlink',
        {
          params: path(organizationSlug, personSlug),
          body: { reason, expectedVersion },
        },
      ),
    ),
  skillLevels: (organizationSlug: string, personSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/skill-levels',
        { params: path(organizationSlug, personSlug) },
      ),
    ),
  history: (organizationSlug: string, personSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/personnel/people/{personSlug}/history', {
        params: path(organizationSlug, personSlug),
      }),
    ),
};
