import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type DraftWorkspace = components['schemas']['TimeEntryDraftWorkspace'];
export type DraftPreview = components['schemas']['TimeEntryDraftPreview'];

export const timeEntryDraftApi = {
  get: (path: { organizationSlug: string; month: string }) =>
    client.GET('/api/organizations/{organizationSlug}/time-reporting/months/{month}/assistant', {
      params: { path },
    }),
  send: (
    path: { organizationSlug: string; month: string },
    body: components['schemas']['DraftTimeEntries'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/time-reporting/months/{month}/assistant/turns',
      {
        params: { path },
        body,
      },
    ),
  apply: (
    path: { organizationSlug: string; month: string },
    body: components['schemas']['ApplyTimeEntryDraft'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/time-reporting/months/{month}/assistant/apply',
      {
        params: { path },
        body,
      },
    ),
  discard: (
    path: { organizationSlug: string; month: string },
    body: components['schemas']['DiscardTimeEntryDraft'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/time-reporting/months/{month}/assistant/discard',
      {
        params: { path },
        body,
      },
    ),
};
