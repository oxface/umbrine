import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type ReportingCoveragePeriod = components['schemas']['ReportingCoveragePeriod'];

export const timeReportingApi = {
  overtimeWeek: (organizationSlug: string, date: string) =>
    client.GET('/api/organizations/{organizationSlug}/time-reporting/overtime/weeks/{date}', {
      params: { path: { organizationSlug, date } },
    }),
  requestActualOvertime: (organizationSlug: string, requestId: string, body: ActualOvertimeForm) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/time-reporting/overtime/requests/{requestId}',
      {
        params: { path: { organizationSlug, requestId } },
        body,
      },
    ),
  requestAdvanceOvertime: (
    organizationSlug: string,
    requestId: string,
    body: AdvanceOvertimeForm,
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/time-reporting/overtime/advance-requests/{requestId}',
      {
        params: { path: { organizationSlug, requestId } },
        body,
      },
    ),
  overtimeApprovals: (organizationSlug: string, month: string) =>
    client.GET('/api/organizations/{organizationSlug}/time-reporting/overtime/approvals/{month}', {
      params: { path: { organizationSlug, month } },
    }),
  decideOvertime: (organizationSlug: string, requestId: string, body: OvertimeDecision) =>
    client.POST(
      '/api/organizations/{organizationSlug}/time-reporting/overtime/requests/{requestId}/decision',
      {
        params: { path: { organizationSlug, requestId } },
        body,
      },
    ),
  ownCoverage: (organizationSlug: string, period: ReportingCoveragePeriod, date: string) =>
    client.GET('/api/organizations/{organizationSlug}/time-reporting/coverage/my', {
      params: { path: { organizationSlug }, query: { period, date } },
    }),
  month: (organizationSlug: string, month?: string) =>
    month
      ? client.GET('/api/organizations/{organizationSlug}/time-reporting/months/{month}', {
          params: { path: { organizationSlug, month } },
        })
      : client.GET('/api/organizations/{organizationSlug}/time-reporting/months/current', {
          params: { path: { organizationSlug } },
        }),
  workOptions: (organizationSlug: string, workDate: string) =>
    client.GET('/api/organizations/{organizationSlug}/time-reporting/work-options/{workDate}', {
      params: { path: { organizationSlug, workDate } },
    }),
  createDraft: (organizationSlug: string, month: string, body: DraftDetails) =>
    client.POST('/api/organizations/{organizationSlug}/time-reporting/months/{month}/entries', {
      params: { path: { organizationSlug, month } },
      body,
    }),
  reviseDraft: (
    organizationSlug: string,
    month: string,
    { entryId, expectedVersion }: EntryVersion,
    body: DraftRevision,
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/time-reporting/months/{month}/entries/{entryId}',
      {
        params: { path: { organizationSlug, month, entryId } },
        body: { ...body, expectedVersion },
      },
    ),
  createAdjustment: (organizationSlug: string, month: string, body: CreateAdjustment) =>
    client.POST('/api/organizations/{organizationSlug}/time-reporting/months/{month}/adjustments', {
      params: { path: { organizationSlug, month } },
      body,
    }),
  reviseAdjustment: (
    organizationSlug: string,
    month: string,
    { entryId, expectedVersion }: EntryVersion,
    body: AdjustmentDetails,
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/time-reporting/months/{month}/adjustments/{entryId}',
      {
        params: { path: { organizationSlug, month, entryId } },
        body: { ...body, expectedVersion },
      },
    ),
  createReallocation: (organizationSlug: string, month: string, body: CreateReallocation) =>
    client.POST(
      '/api/organizations/{organizationSlug}/time-reporting/months/{month}/reallocations',
      {
        params: { path: { organizationSlug, month } },
        body,
      },
    ),
  reviseReallocation: (
    organizationSlug: string,
    month: string,
    reallocationId: string,
    body: ReviseReallocation,
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/time-reporting/months/{month}/reallocations/{reallocationId}',
      {
        params: { path: { organizationSlug, month, reallocationId } },
        body,
      },
    ),
  discardDraft: (
    organizationSlug: string,
    month: string,
    { entryId, expectedVersion }: EntryVersion,
  ) =>
    client.DELETE(
      '/api/organizations/{organizationSlug}/time-reporting/months/{month}/entries/{entryId}',
      {
        params: {
          path: { organizationSlug, month, entryId },
          query: { expectedVersion: Number(expectedVersion) },
        },
      },
    ),
  submitEntries: (organizationSlug: string, month: string, entries: EntryVersion[]) =>
    client.POST('/api/organizations/{organizationSlug}/time-reporting/months/{month}/submit', {
      params: { path: { organizationSlug, month } },
      body: { entries },
    }),
  confirmEntries: (organizationSlug: string, month: string, entries: EntryVersion[]) =>
    client.POST('/api/organizations/{organizationSlug}/time-reporting/months/{month}/confirm', {
      params: { path: { organizationSlug, month } },
      body: { entries },
    }),
  reviewEntries: (organizationSlug: string, month: string) =>
    client.GET('/api/organizations/{organizationSlug}/time-reporting/reviews/{month}', {
      params: { path: { organizationSlug, month } },
    }),
  approveEntry: (organizationSlug: string, { entryId, expectedVersion }: EntryVersion) =>
    client.POST('/api/organizations/{organizationSlug}/time-reporting/reviews/{entryId}/approve', {
      params: { path: { organizationSlug, entryId } },
      body: { expectedVersion },
    }),
  approveEntries: (organizationSlug: string, entries: EntryVersion[]) =>
    client.POST('/api/organizations/{organizationSlug}/time-reporting/reviews/approve', {
      params: { path: { organizationSlug } },
      body: { entries },
    }),
  returnEntry: (
    organizationSlug: string,
    { entryId, expectedVersion }: EntryVersion,
    reason: string,
  ) =>
    client.POST('/api/organizations/{organizationSlug}/time-reporting/reviews/{entryId}/return', {
      params: { path: { organizationSlug, entryId } },
      body: { expectedVersion, reason },
    }),
};

export type ReportingPeriod = Awaited<ReturnType<typeof timeReportingApi.month>>;
export type TimeEntry = ReportingPeriod['entries'][number];
export type ReportingPeriodDates = Pick<ReportingPeriod, 'month' | 'today'>;

export type CreateReallocation = components['schemas']['CreateWorkReallocation'];
export type ReviseReallocation = components['schemas']['ReviseWorkReallocation'];
export type CreateAdjustment = components['schemas']['CreateHoursAdjustment'];
export type AdjustmentDetails = Omit<
  components['schemas']['ReviseHoursAdjustment'],
  'expectedVersion'
>;
export type DraftDetails = components['schemas']['CreateTimeEntry'];
export type DraftRevision = Omit<components['schemas']['ReviseTimeEntry'], 'expectedVersion'>;
export type EntryVersion = components['schemas']['TimeEntryVersion'];
export type AdvanceOvertimeForm = components['schemas']['RequestAdvanceOvertime'];
export type ActualOvertimeForm = components['schemas']['RequestActualOvertime'];
export type ActualOvertimeCandidate = components['schemas']['ActualOvertimeCandidate'];
export type OvertimeRequest = components['schemas']['ReportedOvertimeRequest'];
export type OvertimeDecision = components['schemas']['DecideOvertime'];

export function entryVersion(entry: TimeEntry): EntryVersion {
  return { entryId: entry.id, expectedVersion: entry.version };
}
