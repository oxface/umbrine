import { client, parameters, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type HandbookPageSummary = components['schemas']['HandbookPageSummary'];

export const handbookApi = {
  pages: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/handbook/pages', {
        params: parameters(organizationSlug),
      }),
    ),
  page: (organizationSlug: string, pageSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/handbook/pages/{pageSlug}', {
        params: { path: { organizationSlug, pageSlug } },
      }),
    ),
};
