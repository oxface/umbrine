import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type ReviewPreparationNotification = components['schemas']['ReviewPreparationNotification'];

const prepare = '/api/organizations/{organizationSlug}/employee/notifications/review-preparation';

export function listNotifications(organizationSlug: string, pageIndex: number, pageSize: number) {
  return client.GET(prepare, {
    params: { ...parameters(organizationSlug), query: { pageIndex, pageSize } },
  });
}

export function markNotificationRead(
  organizationSlug: string,
  notification: ReviewPreparationNotification,
) {
  return client.PUT(`${prepare}/read`, {
    params: parameters(organizationSlug),
    body: { personId: notification.personId, targetOn: notification.preparation.targetOn },
  });
}
