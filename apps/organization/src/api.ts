import createClient from 'openapi-fetch';
import type { components, paths } from './generated/api';

export type Session = components['schemas']['SessionResponse'];
export type Invitation = components['schemas']['InvitationSummary'];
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

const parameters = (organizationSlug: string) => ({ path: { organizationSlug } });
const csrf = (token: string) => ({ 'X-CSRF-TOKEN': token });

export const api = {
  invitations: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/invitations', {
        params: parameters(organizationSlug),
      }),
    ),
  createInvitation: (organizationSlug: string, email: string, token: string) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/invitations', {
        params: parameters(organizationSlug),
        body: { email },
        headers: csrf(token),
      }),
    ),
  revokeInvitation: (organizationSlug: string, invitation: Invitation, token: string) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/invitations/{invitationId}/revoke', {
        params: { path: { organizationSlug, invitationId: invitation.id } },
        body: { expectedVersion: invitation.version },
        headers: csrf(token),
      }),
    ),
  invitation: (invitationToken: string) =>
    unwrap(
      client.GET('/api/invitations/{invitationToken}', { params: { path: { invitationToken } } }),
    ),
  acceptInvitation: (invitationToken: string, token: string) =>
    unwrap(
      client.POST('/api/invitations/{invitationToken}/accept', {
        params: { path: { invitationToken } },
        headers: csrf(token),
      }),
    ),
  session: () => unwrap(client.GET('/api/session')),
  organizations: () => unwrap(client.GET('/api/organizations')),
  createOrganization: (name: string, token: string) =>
    unwrap(client.POST('/api/organizations', { body: { name }, headers: csrf(token) })),
  organization: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}', { params: parameters(organizationSlug) }),
    ),
  members: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/members', {
        params: parameters(organizationSlug),
      }),
    ),
  history: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/history', {
        params: parameters(organizationSlug),
      }),
    ),
  renameOrganization: (
    organizationSlug: string,
    body: components['schemas']['RenameOrganization'],
    token: string,
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}', {
        params: parameters(organizationSlug),
        body,
        headers: csrf(token),
      }),
    ),
  changeOrganizationSlug: (
    organizationSlug: string,
    body: components['schemas']['ChangeOrganizationSlug'],
    token: string,
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/slug', {
        params: parameters(organizationSlug),
        body,
        headers: csrf(token),
      }),
    ),
  suspendMembership: (organizationSlug: string, member: Membership, token: string) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/members/{userId}/suspend', {
        params: { path: { organizationSlug, userId: member.userId } },
        body: { expectedVersion: member.version },
        headers: csrf(token),
      }),
    ),
};
