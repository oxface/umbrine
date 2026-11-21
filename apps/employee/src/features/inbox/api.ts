import { client, parameters, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type InboxItem = components['schemas']['GrowthInboxItem'];
export type ObjectiveInboxItem = InboxItem & { objectiveSlug: string };
export type InboxPage = components['schemas']['PagedResultOfGrowthInboxItem'];

export function loadInbox(organizationSlug: string, pageIndex: number, pageSize: number) {
  return unwrap(
    client.GET('/api/organizations/{organizationSlug}/employee/inbox', {
      params: { ...parameters(organizationSlug), query: { pageIndex, pageSize } },
    }),
  );
}
