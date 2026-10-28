import { client, unwrap, parameters, csrf } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export { ApiError } from '@umbrine/api-client';

export type Invitation = components['schemas']['InvitationSummary'];
export type Role = components['schemas']['BusinessRole'];
export type GrantAdministration = components['schemas']['BusinessGrantAdministration'];
export type Membership = components['schemas']['MembershipSummary'];

export const api = {
  createRole: (
    organizationSlug: string,
    body: components['schemas']['CreateBusinessRole'],
    token: string,
  ) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/business-roles', {
        params: parameters(organizationSlug),
        body,
        headers: csrf(token),
      }),
    ),
  updateRole: (
    organizationSlug: string,
    roleSlug: string,
    body: components['schemas']['UpdateBusinessRole'],
    token: string,
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/business-roles/{roleSlug}', {
        params: { path: { organizationSlug, roleSlug } },
        body,
        headers: csrf(token),
      }),
    ),
  changeRoleMember: (
    organizationSlug: string,
    roleSlug: string,
    userId: string,
    body: components['schemas']['ChangeBusinessRoleMembership'],
    token: string,
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/business-roles/{roleSlug}/members/{userId}',
        { params: { path: { organizationSlug, roleSlug, userId } }, body, headers: csrf(token) },
      ),
    ),
  businessGrants: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/business-grants', {
        params: parameters(organizationSlug),
      }),
    ),
  changeBusinessGrant: (
    organizationSlug: string,
    userId: string,
    change: components['schemas']['ChangeBusinessGrant'],
    token: string,
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/business-grants/{userId}', {
        params: { path: { organizationSlug, userId } },
        body: change,
        headers: csrf(token),
      }),
    ),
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
