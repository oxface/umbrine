import { useQuery } from '@tanstack/react-query';
import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
import { useAccount } from '@umbrine/auth';
import { timeReportingQueryKey, type ReportingCoveragePeriod } from '@umbrine/time-reporting-work';

export type PersonProjectReportingCoverage =
  components['schemas']['PersonProjectReportingCoverage'];
export type ProjectReportingHours = components['schemas']['ProjectReportingHours'];

export function useProjectReportingCoverage(
  organizationSlug: string,
  period: ReportingCoveragePeriod,
  date: string,
  projectId: string | undefined,
  page: { index: number; size: number },
) {
  const { user } = useAccount();

  return useQuery({
    queryKey: [
      ...timeReportingQueryKey(user.id, organizationSlug),
      'project-coverage',
      period,
      date,
      projectId,
      page,
    ],
    queryFn: () =>
      client.GET('/api/organizations/{organizationSlug}/time-reporting/coverage/projects', {
        params: {
          ...parameters(organizationSlug),
          query: { projectId, period, date, PageIndex: page.index, PageSize: page.size },
        },
      }),
    meta: { errorDisplay: 'inline' },
  });
}
