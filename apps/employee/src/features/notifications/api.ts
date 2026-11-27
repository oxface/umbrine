import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type GrowthNotification = components['schemas']['GrowthNotification'];

const reviews = '/api/organizations/{organizationSlug}/employee/notifications/growth';

export function listNotifications(organizationSlug: string, pageIndex: number, pageSize: number) {
  return client.GET(reviews, {
    params: { ...parameters(organizationSlug), query: { pageIndex, pageSize } },
  });
}

export function markNotificationRead(organizationSlug: string, notification: GrowthNotification) {
  return client.PUT(`${reviews}/read`, {
    params: parameters(organizationSlug),
    body: notification.key,
  });
}
