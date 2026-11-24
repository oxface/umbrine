import { useQuery } from '@tanstack/react-query';
import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
import { useAccount } from '@umbrine/auth';
import type { ReportingCoveragePeriod } from './api';
import { timeReportingQueryKey } from './useTimeReporting';

export type ProjectReviewOverviewRow = components['schemas']['ProjectReviewOverviewRow'];
export type ProjectReviewOverviewFilter = NonNullable<
  components['schemas']['ProjectReviewOverviewFilter']
>;
export type AccountProjectReviewRollup = components['schemas']['AccountProjectReviewRollup'];

export type ProjectReviewSelection = {
  projectId: string;
  projectName: string;
  period: ReportingCoveragePeriod;
  date: string;
};

export function useProjectReviewOverview(
  organizationSlug: string,
  scope: 'reviewer' | 'organization',
  selection: {
    period: ReportingCoveragePeriod;
    date?: string;
    status: ProjectReviewOverviewFilter;
    reviewerPersonId?: string;
    pageIndex: number;
    pageSize: number;
  },
) {
  const { user } = useAccount();
  const { period, date, status, reviewerPersonId, pageIndex, pageSize } = selection;
  const query = { period, date, status, PageIndex: pageIndex, PageSize: pageSize };
  const path = parameters(organizationSlug);

  return useQuery({
    queryKey: [
      ...timeReportingQueryKey(user.id, organizationSlug),
      'project-overview',
      scope,
      selection,
    ],
    queryFn: () =>
      scope === 'organization'
        ? client.GET(
            '/api/organizations/{organizationSlug}/time-reporting/coverage/project-reviews/organization',
            {
              params: { ...path, query: { ...query, reviewerPersonId } },
            },
          )
        : client.GET(
            '/api/organizations/{organizationSlug}/time-reporting/coverage/project-reviews/mine',
            {
              params: { ...path, query },
            },
          ),
    meta: { errorDisplay: 'inline' },
  });
}
