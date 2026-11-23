import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type ScreeningReview = components['schemas']['ScreeningReview'];
export type ScreeningOutcome = NonNullable<components['schemas']['ScreeningOutcome']>;
export function screeningOutcomeKey(outcome: unknown) {
  return outcome === 'Reject'
    ? 'screening.Reject'
    : outcome === 'ProceedToInterview'
      ? 'screening.ProceedToInterview'
      : 'screening.awaiting';
}
export const screeningApi = {
  get: (organizationSlug: string, considerationSlug: string) =>
    client.GET(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/screening-decision',
      { params: { path: { organizationSlug, considerationSlug } } },
    ),
  record: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['RecordScreeningDecision'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/screening-decision',
      { params: { path: { organizationSlug, considerationSlug } }, body },
    ),
};
