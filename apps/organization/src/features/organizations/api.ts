import { client, unwrap, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export { ApiError } from '@umbrine/api-client';

export type Invitation = components['schemas']['InvitationSummary'];
export type Role = components['schemas']['BusinessRole'];
export type GrantAdministration = components['schemas']['BusinessGrantAdministration'];
export type Membership = components['schemas']['MembershipSummary'];

export type WorkingCalendar = components['schemas']['WorkingCalendar'];
export type SaveWorkingCalendar = components['schemas']['SaveWorkingCalendar'];

export const api = {
  createRole: (organizationSlug: string, body: components['schemas']['CreateBusinessRole']) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/business-roles', {
        params: parameters(organizationSlug),
        body,
      }),
    ),
  updateRole: (
    organizationSlug: string,
    roleSlug: string,
    body: components['schemas']['UpdateBusinessRole'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/business-roles/{roleSlug}', {
        params: { path: { organizationSlug, roleSlug } },
        body,
      }),
    ),
  changeRoleMember: (
    organizationSlug: string,
    roleSlug: string,
    userId: string,
    body: components['schemas']['ChangeBusinessRoleMembership'],
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/business-roles/{roleSlug}/members/{userId}',
        { params: { path: { organizationSlug, roleSlug, userId } }, body },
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
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/business-grants/{userId}', {
        params: { path: { organizationSlug, userId } },
        body: change,
      }),
    ),
  invitations: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/invitations', {
        params: parameters(organizationSlug),
      }),
    ),
  createInvitation: (organizationSlug: string, email: string) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/invitations', {
        params: parameters(organizationSlug),
        body: { email },
      }),
    ),
  revokeInvitation: (organizationSlug: string, invitation: Invitation) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/invitations/{invitationId}/revoke', {
        params: { path: { organizationSlug, invitationId: invitation.id } },
        body: { expectedVersion: invitation.version },
      }),
    ),
  invitation: (invitationToken: string) =>
    unwrap(
      client.GET('/api/invitations/{invitationToken}', { params: { path: { invitationToken } } }),
    ),
  acceptInvitation: (invitationToken: string) =>
    unwrap(
      client.POST('/api/invitations/{invitationToken}/accept', {
        params: { path: { invitationToken } },
      }),
    ),
  organizations: () => unwrap(client.GET('/api/organizations')),
  createOrganization: (name: string) =>
    unwrap(client.POST('/api/organizations', { body: { name } })),
  organization: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}', { params: parameters(organizationSlug) }),
    ),
  workingCalendar: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/working-calendar', {
        params: parameters(organizationSlug),
      }),
    ),
  saveWorkingCalendar: (organizationSlug: string, body: SaveWorkingCalendar) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/working-calendar', {
        params: parameters(organizationSlug),
        body,
      }),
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
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}', {
        params: parameters(organizationSlug),
        body,
      }),
    ),
  changeOrganizationSlug: (
    organizationSlug: string,
    body: components['schemas']['ChangeOrganizationSlug'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/slug', {
        params: parameters(organizationSlug),
        body,
      }),
    ),
  suspendMembership: (organizationSlug: string, member: Membership) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/members/{userId}/suspend', {
        params: { path: { organizationSlug, userId: member.userId } },
        body: { expectedVersion: member.version },
      }),
    ),
};
