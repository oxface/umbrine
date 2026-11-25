import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type InboxItem = components['schemas']['EmployeeInboxItem'];
export type ObjectiveInboxItem = InboxItem & { objectiveSlug: string };
export type InboxPage = components['schemas']['PagedResultOfEmployeeInboxItem'];
type LeaveInboxAction = Extract<InboxItem['action'], 'ApproveLeave' | 'RespondToLeaveCoverage'>;
export type LeaveInboxItem = InboxItem & {
  action: LeaveInboxAction;
  leave: NonNullable<InboxItem['leave']>;
};

export function isLeaveInboxItem(item: InboxItem): item is LeaveInboxItem {
  return (
    item.leave != null &&
    (item.action === 'ApproveLeave' || item.action === 'RespondToLeaveCoverage')
  );
}

export function employeeInboxKey(userId: string, organizationSlug: string) {
  return ['employee-inbox', userId, organizationSlug] as const;
}

export function loadInbox(organizationSlug: string, pageIndex: number, pageSize: number) {
  return client.GET('/api/organizations/{organizationSlug}/employee/inbox', {
    params: { ...parameters(organizationSlug), query: { pageIndex, pageSize } },
  });
}

export function loadAssignedLeave(organizationSlug: string, id: string) {
  return client.GET(
    '/api/organizations/{organizationSlug}/personnel/absences/{id}/assigned-action',
    {
      params: { path: { organizationSlug, id } },
    },
  );
}

export function confirmExternalChecklistActivity(
  organizationSlug: string,
  activityId: string,
  process: 'onboarding' | 'offboarding',
) {
  return client.POST(
    process === 'offboarding'
      ? '/api/organizations/{organizationSlug}/personnel/offboarding/activities/{activityId}/complete'
      : '/api/organizations/{organizationSlug}/personnel/onboarding/activities/{activityId}/complete',
    { params: { path: { organizationSlug, activityId } } },
  );
}
