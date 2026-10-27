import createClient from 'openapi-fetch';
import type { components, paths } from './generated/api';

export type Session = components['schemas']['SessionResponse'];
export type Membership = components['schemas']['MembershipSummary'];

export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
  ) {
    super(message);
  }
}

const client = createClient<paths>({ credentials: 'same-origin' });

async function unwrap<T>(
  request: Promise<{
    data?: T;
    error?: components['schemas']['ProblemDetails'];
    response: Response;
  }>,
): Promise<T> {
  const { data, error, response } = await request;
  if (!response.ok)
    throw new ApiError(
      response.status,
      error?.title ?? 'We could not complete this request. Please try again.',
    );
  // The generated endpoint response determines T, including undefined for a 204 response.
  return data!;
}

const parameters = (organizationId: string) => ({ path: { organizationId } });
const csrf = (token: string) => ({ 'X-CSRF-TOKEN': token });

export const api = {
  session: () => unwrap(client.GET('/api/session')),
  organizations: () => unwrap(client.GET('/api/organizations')),
  createOrganization: (name: string, token: string) =>
    unwrap(client.POST('/api/organizations', { body: { name }, headers: csrf(token) })),
  organization: (organizationId: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationId}', { params: parameters(organizationId) }),
    ),
  members: (organizationId: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationId}/members', {
        params: parameters(organizationId),
      }),
    ),
  history: (organizationId: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationId}/history', {
        params: parameters(organizationId),
      }),
    ),
  renameOrganization: (
    organizationId: string,
    body: components['schemas']['RenameOrganization'],
    token: string,
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationId}', {
        params: parameters(organizationId),
        body,
        headers: csrf(token),
      }),
    ),
  suspendMembership: (organizationId: string, member: Membership, token: string) =>
    unwrap(
      client.POST('/api/organizations/{organizationId}/members/{userId}/suspend', {
        params: { path: { organizationId, userId: member.userId } },
        body: { expectedVersion: member.version },
        headers: csrf(token),
      }),
    ),
};
