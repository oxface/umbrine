import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
import { toInboxItem, type InboxItem } from './inbox-item';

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
