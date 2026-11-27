import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
import type { ChecklistInboxFocus } from './checklist-inbox-links';
import { checklistInboxItem, toInboxItem, type InboxItem } from './inbox-item';

export type InboxPage = Omit<components['schemas']['PagedResultOfEmployeeInboxItem'], 'items'> & {
  items: InboxItem[];
};

export function employeeInboxKey(userId: string, organizationSlug: string) {
  return ['employee-inbox', userId, organizationSlug] as const;
}

export async function loadInbox(
  organizationSlug: string,
  pageIndex: number,
  pageSize: number,
): Promise<InboxPage> {
  const page = await client.GET('/api/organizations/{organizationSlug}/employee/inbox', {
    params: { ...parameters(organizationSlug), query: { pageIndex, pageSize } },
  });
  return { ...page, items: page.items.map(toInboxItem) };
}

export async function loadChecklistActivity(
  organizationSlug: string,
  { process, activityId }: ChecklistInboxFocus,
) {
  const activity = await client.GET(
    process === 'offboarding'
      ? '/api/organizations/{organizationSlug}/personnel/offboarding/activities/{activityId}/mine'
      : '/api/organizations/{organizationSlug}/personnel/onboarding/activities/{activityId}/mine',
    { params: { path: { organizationSlug, activityId } } },
  );
  return checklistInboxItem(activity, process);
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
