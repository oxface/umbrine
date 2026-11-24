import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type PersonReportingCoverage = components['schemas']['PersonReportingCoverage'];
export type ReportingCoveragePeriod = components['schemas']['ReportingCoveragePeriod'];
export type ReportingMonthReadiness = components['schemas']['ReportingMonthReadiness'];

export type ReportingSettings = components['schemas']['TimeReportingSettings'];
export type ReportingSettingsWorkspace = components['schemas']['TimeReportingSettingsWorkspace'];
export type SaveReportingSettings = components['schemas']['SaveTimeReportingSettings'];

export const reportingSettingsApi = {
  preview: (organizationSlug: string, body: components['schemas']['PreviewReportingDeadline']) =>
    client.POST('/api/organizations/{organizationSlug}/time-reporting/settings/deadline-preview', {
      params: parameters(organizationSlug),
      body,
    }),
  get: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/time-reporting/settings', {
      params: parameters(organizationSlug),
    }),
  save: (organizationSlug: string, body: SaveReportingSettings) =>
    client.PUT('/api/organizations/{organizationSlug}/time-reporting/settings', {
      params: parameters(organizationSlug),
      body,
    }),
};

export function reportingSettingsKey(userId: string, organizationSlug: string) {
  return ['time-reporting-settings', userId, organizationSlug] as const;
}

export function reportingCoverageKey(userId: string, organizationSlug: string) {
  return ['people-reporting-coverage', userId, organizationSlug] as const;
}

export function listPeopleReportingCoverage(
  organizationSlug: string,
  {
    period,
    date,
    pageIndex,
    pageSize,
  }: {
    period: ReportingCoveragePeriod;
    date?: string;
    pageIndex: number;
    pageSize: number;
  },
) {
  return client.GET('/api/organizations/{organizationSlug}/time-reporting/coverage/people', {
    params: {
      ...parameters(organizationSlug),
      query: { period, date, PageIndex: pageIndex, PageSize: pageSize },
    },
  });
}

export function closeReportingMonth(
  organizationSlug: string,
  personId: string,
  month: string,
  countPendingLeave: boolean,
) {
  return client.POST(
    '/api/organizations/{organizationSlug}/time-reporting/coverage/people/{personId}/months/{month}/close',
    {
      params: { path: { organizationSlug, personId, month } },
      body: { countPendingLeave },
    },
  );
}

export type AbsenceProposal = components['schemas']['AbsenceReconciliationProposal'];
export type AbsenceProposalStatus = components['schemas']['AbsenceReconciliationStatus'];

export const absenceReconciliationApi = {
  list: (
    organizationSlug: string,
    status: AbsenceProposalStatus | undefined,
    index: number,
    size: number,
  ) =>
    client.GET('/api/organizations/{organizationSlug}/time-reporting/absence-adjustments', {
      params: {
        ...parameters(organizationSlug),
        query: { status, PageIndex: index, PageSize: size },
      },
    }),
  approve: (organizationSlug: string, proposal: AbsenceProposal) =>
    client.POST(
      '/api/organizations/{organizationSlug}/time-reporting/absence-adjustments/{proposalId}/approve',
      {
        params: { path: { organizationSlug, proposalId: proposal.id } },
        body: { expectedVersion: proposal.version },
      },
    ),
};
