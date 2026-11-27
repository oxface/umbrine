import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type EmployeeNotification = components['schemas']['EmployeeNotification'];
export type EmployeeWorkflowNotice = components['schemas']['EmployeeWorkflowNotice'];
export type GrowthNotification = components['schemas']['GrowthNotification'];
export type ProbationNotification = components['schemas']['ProbationNotification'];
export type ChecklistNotification = components['schemas']['ChecklistNotification'];
export type LeaveNotification = components['schemas']['LeaveNotification'];

const notifications = '/api/organizations/{organizationSlug}/employee/notifications';

export const workflowEmailPreferences = {
  get: (organizationSlug: string) =>
    client.GET(`${notifications}/preferences`, { params: parameters(organizationSlug) }),
  save: (organizationSlug: string, emailEnabled: boolean) =>
    client.PUT(`${notifications}/preferences`, {
      params: parameters(organizationSlug),
      body: { emailEnabled },
    }),
};

export const employeeNotificationsKey = (userId: string, organizationSlug: string) =>
  ['employee-notifications', userId, organizationSlug] as const;

export function listNotifications(organizationSlug: string, pageIndex: number, pageSize: number) {
  return client.GET(notifications, {
    params: { ...parameters(organizationSlug), query: { pageIndex, pageSize } },
  });
}

export function markNotificationRead(organizationSlug: string, item: EmployeeNotification) {
  if (item.growth) {
    return client.PUT(`${notifications}/growth/read`, {
      params: parameters(organizationSlug),
      body: item.growth.key,
    });
  }

  if (item.leave) {
    return client.PUT(`${notifications}/leave/read`, {
      params: parameters(organizationSlug),
      body: item.leave.key,
    });
  }

  if (item.probation) {
    return client.PUT(`${notifications}/probation/read`, {
      params: parameters(organizationSlug),
      body: item.probation.key,
    });
  }

  if (item.checklist) {
    return client.PUT(`${notifications}/checklists/read`, {
      params: parameters(organizationSlug),
      body: item.checklist.key,
    });
  }

  if (item.workflow) {
    return client.PUT(`${notifications}/workflow/read`, {
      params: parameters(organizationSlug),
      body: item.workflow.notice.key,
    });
  }

  throw new Error('Missing notification source');
}
