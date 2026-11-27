import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type ReviewNotification = components['schemas']['ReviewNotification'];

const reviews = '/api/organizations/{organizationSlug}/employee/notifications/performance-reviews';

export function listNotifications(organizationSlug: string, pageIndex: number, pageSize: number) {
  return client.GET(reviews, {
    params: { ...parameters(organizationSlug), query: { pageIndex, pageSize } },
  });
}

export function markNotificationRead(organizationSlug: string, notification: ReviewNotification) {
  return client.PUT(`${reviews}/read`, {
    params: parameters(organizationSlug),
    body: notification.key,
  });
}
