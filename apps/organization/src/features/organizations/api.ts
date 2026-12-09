import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export { ApiError } from '@umbrine/api-client';

export type Invitation = components['schemas']['InvitationSummary'];
export type Role = components['schemas']['BusinessRole'];
export type GrantAdministration = components['schemas']['BusinessGrantAdministration'];
export type ScheduleSuspension = components['schemas']['ScheduleMembershipSuspension'];
export type Membership = components['schemas']['MembershipSummary'];
export type ReadmitMembership = components['schemas']['ReadmitMembership'];
export type ChangeMembershipAuthority = components['schemas']['ChangeMembershipAuthority'];

export type WorkingCalendar = components['schemas']['WorkingCalendar'];
export type SaveWorkingCalendar = components['schemas']['SaveWorkingCalendar'];

export const api = {
  permissions: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/permissions', {
      params: parameters(organizationSlug),
    }),
  createRole: (organizationSlug: string, body: components['schemas']['CreateBusinessRole']) =>
    client.POST('/api/organizations/{organizationSlug}/business-roles', {
      params: parameters(organizationSlug),
      body,
    }),
  updateRole: (
    organizationSlug: string,
    roleSlug: string,
    body: components['schemas']['UpdateBusinessRole'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/business-roles/{roleSlug}', {
      params: { path: { organizationSlug, roleSlug } },
      body,
    }),
  changeRoleMember: (
    organizationSlug: string,
    roleSlug: string,
    userId: string,
    body: components['schemas']['ChangeBusinessRoleMembership'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/business-roles/{roleSlug}/members/{userId}', {
      params: { path: { organizationSlug, roleSlug, userId } },
      body,
    }),
  businessGrants: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/business-grants', {
      params: parameters(organizationSlug),
    }),
  changeBusinessGrant: (
    organizationSlug: string,
    userId: string,
    change: components['schemas']['ChangeBusinessGrant'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/business-grants/{userId}', {
      params: { path: { organizationSlug, userId } },
      body: change,
    }),
  invitations: (organizationSlug: string, page: { index: number; size: number }) =>
    client.GET('/api/organizations/{organizationSlug}/invitations', {
      params: {
        ...parameters(organizationSlug),
        query: { PageIndex: page.index, PageSize: page.size },
      },
    }),
  createInvitation: (organizationSlug: string, email: string) =>
    client.POST('/api/organizations/{organizationSlug}/invitations', {
      params: parameters(organizationSlug),
      body: { email },
    }),
  revokeInvitation: (organizationSlug: string, invitation: Invitation) =>
    client.POST('/api/organizations/{organizationSlug}/invitations/{invitationId}/revoke', {
      params: { path: { organizationSlug, invitationId: invitation.id } },
      body: { expectedVersion: invitation.version },
    }),
  invitation: (invitationToken: string) =>
    client.GET('/api/invitations/{invitationToken}', { params: { path: { invitationToken } } }),
  acceptInvitation: (invitationToken: string) =>
    client.POST('/api/invitations/{invitationToken}/accept', {
      params: { path: { invitationToken } },
    }),
  organizations: () => client.GET('/api/organizations'),
  createOrganization: (body: { name: string; isDemo: boolean }) =>
    client.POST('/api/organizations', { body }),
  organization: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}', { params: parameters(organizationSlug) }),
  workingCalendar: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/working-calendar', {
      params: parameters(organizationSlug),
    }),
  workingCalendarConfiguration: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/working-calendar/configuration', {
      params: parameters(organizationSlug),
    }),
  saveWorkingCalendar: (organizationSlug: string, body: SaveWorkingCalendar) =>
    client.PUT('/api/organizations/{organizationSlug}/working-calendar', {
      params: parameters(organizationSlug),
      body,
    }),
  members: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/members', {
      params: parameters(organizationSlug),
    }),
  history: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/history', {
      params: parameters(organizationSlug),
    }),
  renameOrganization: (
    organizationSlug: string,
    body: components['schemas']['RenameOrganization'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}', {
      params: parameters(organizationSlug),
      body,
    }),
  changeOrganizationSlug: (
    organizationSlug: string,
    body: components['schemas']['ChangeOrganizationSlug'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/slug', {
      params: parameters(organizationSlug),
      body,
    }),
  scheduleMembershipSuspension: (
    organizationSlug: string,
    userId: string,
    body: ScheduleSuspension,
  ) =>
    client.POST('/api/organizations/{organizationSlug}/members/{userId}/suspension', {
      params: { path: { organizationSlug, userId } },
      body,
    }),
  cancelMembershipSuspension: (organizationSlug: string, member: Membership) =>
    client.POST('/api/organizations/{organizationSlug}/members/{userId}/suspension/cancel', {
      params: { path: { organizationSlug, userId: member.userId } },
      body: { expectedVersion: member.version },
    }),
  changeTechnicalAdministration: (
    organizationSlug: string,
    userId: string,
    body: ChangeMembershipAuthority,
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/members/{userId}/technical-administration', {
      params: { path: { organizationSlug, userId } },
      body,
    }),
  changeBusinessGrantAuthority: (
    organizationSlug: string,
    userId: string,
    body: ChangeMembershipAuthority,
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/members/{userId}/business-grant-authority', {
      params: { path: { organizationSlug, userId } },
      body,
    }),
  readmitMembership: (organizationSlug: string, userId: string, body: ReadmitMembership) =>
    client.POST('/api/organizations/{organizationSlug}/members/{userId}/readmission', {
      params: { path: { organizationSlug, userId } },
      body,
    }),
  suspendMembership: (organizationSlug: string, member: Membership) =>
    client.POST('/api/organizations/{organizationSlug}/members/{userId}/suspend', {
      params: { path: { organizationSlug, userId: member.userId } },
      body: { expectedVersion: member.version },
    }),
};
