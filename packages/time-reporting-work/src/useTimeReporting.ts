import {
  queryOptions,
  useMutation,
  useQueries,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount, useSession } from '@umbrine/auth';
import {
  timeReportingApi,
  entryVersion,
  type DraftRevision,
  type AdjustmentDetails,
  type CreateReallocation,
  type EntryVersion,
  type ActualOvertimeForm,
  type AdvanceOvertimeForm,
  type OvertimeDecision,
  type ReportingCoveragePeriod,
  type ReportingPeriod,
  type TimeEntry,
} from './api';

export function timeReportingQueryKey(userId: string | undefined, organizationSlug: string) {
  return ['time-reporting', userId, organizationSlug] as const;
}

function useReportingKey(organizationSlug: string) {
  const { user } = useAccount();

  return timeReportingQueryKey(user.id, organizationSlug);
}

export function reportingMonthQueryOptions(
  userId: string | undefined,
  organizationSlug: string,
  month?: string,
) {
  return queryOptions({
    queryKey: [...timeReportingQueryKey(userId, organizationSlug), 'month', month ?? 'current'],
    queryFn: () => timeReportingApi.month(organizationSlug, month),
    enabled: userId !== undefined,
    meta: { errorDisplay: 'inline' },
  });
}

export function useReportingMonth(organizationSlug: string, month?: string) {
  const session = useSession();
  const userId = session.isSuccess ? session.data.user.id : undefined;
  return useQuery(reportingMonthQueryOptions(userId, organizationSlug, month));
}

export function useReportingCoverage(
  organizationSlug: string,
  period: ReportingCoveragePeriod,
  date: string,
) {
  return useQuery({
    queryKey: [...useReportingKey(organizationSlug), 'coverage', period, date],
    queryFn: () => timeReportingApi.ownCoverage(organizationSlug, period, date),
    meta: { errorDisplay: 'inline' },
  });
}

export function useReportingWorkOptions(organizationSlug: string, workDate: string) {
  return useQuery({
    queryKey: [...useReportingKey(organizationSlug), 'options', workDate],
    queryFn: () => timeReportingApi.workOptions(organizationSlug, workDate),
    enabled: Boolean(workDate),
    meta: { errorDisplay: 'inline' },
  });
}

export function useReportingEntries(
  organizationSlug: string,
  months: string[],
  ownPeriod: ReportingPeriod | undefined,
) {
  const reportingKey = useReportingKey(organizationSlug);
  const queries = useQueries({
    queries: months
      .filter((month) => month !== ownPeriod?.month)
      .map((month) => ({
        queryKey: [...reportingKey, ownPeriod ? 'month' : 'reviews', month],
        queryFn: () =>
          ownPeriod
            ? timeReportingApi.month(organizationSlug, month)
            : timeReportingApi.reviewEntries(organizationSlug, month),
        meta: { errorDisplay: 'inline' as const },
      })),
  });
  const error = queries.find((query) => query.error)?.error ?? null;
  const isPending = queries.some((query) => query.isPending);
  const data =
    !error && !isPending
      ? [
          ...(ownPeriod && months.includes(ownPeriod.month) ? ownPeriod.entries : []),
          ...queries.flatMap((query) =>
            Array.isArray(query.data) ? query.data : (query.data?.entries ?? []),
          ),
        ]
      : undefined;

  const hasUnmappedAbsence =
    (ownPeriod?.hasUnmappedAbsence && months.includes(ownPeriod.month)) ||
    queries.some(
      (query) => query.data && !Array.isArray(query.data) && query.data.hasUnmappedAbsence,
    );

  return {
    data,
    error,
    isPending,
    hasUnmappedAbsence,
    refetch: () => Promise.all(queries.map((query) => query.refetch())),
  };
}

function useReportingMutation<Variables, Result>(
  organizationSlug: string,
  mutationFn: (variables: Variables) => Promise<Result>,
) {
  const client = useQueryClient();
  const queryKey = useReportingKey(organizationSlug);

  return useMutation({
    mutationFn,
    meta: { errorDisplay: 'inline' },
    onSuccess: () => client.invalidateQueries({ queryKey }),
    onError: (error) => {
      if (error instanceof ApiError && (error.status === 404 || error.status === 409)) {
        return client.invalidateQueries({ queryKey });
      }
    },
  });
}

export function useSaveTimeEntry(organizationSlug: string, month: string, entry?: TimeEntry) {
  return useReportingMutation(organizationSlug, (details: DraftRevision) =>
    entry
      ? timeReportingApi.reviseDraft(organizationSlug, month, entryVersion(entry), details)
      : timeReportingApi.createDraft(organizationSlug, month, details),
  );
}

export function useSaveHoursAdjustment(organizationSlug: string, entry: TimeEntry) {
  return useReportingMutation(
    organizationSlug,
    ({ month, ...details }: AdjustmentDetails & { month: string }) =>
      entry.adjustment
        ? timeReportingApi.reviseAdjustment(organizationSlug, month, entryVersion(entry), details)
        : timeReportingApi.createAdjustment(organizationSlug, month, {
            ...details,
            originalEntryId: entry.id,
          }),
  );
}

export function useSaveWorkReallocation(organizationSlug: string, source: TimeEntry) {
  return useReportingMutation(
    organizationSlug,
    ({ month, ...details }: Omit<CreateReallocation, 'originalEntryId'> & { month: string }) =>
      source.reallocation
        ? timeReportingApi.reviseReallocation(organizationSlug, month, source.reallocation.id, {
            ...details,
            expectedVersion: source.version,
          })
        : timeReportingApi.createReallocation(organizationSlug, month, {
            ...details,
            originalEntryId: source.id,
          }),
  );
}

export function useDiscardTimeEntry(organizationSlug: string, month: string) {
  return useReportingMutation(organizationSlug, (entry: TimeEntry) =>
    timeReportingApi.discardDraft(organizationSlug, month, entryVersion(entry)),
  );
}

export function useChangeEntrySelection(organizationSlug: string, month: string) {
  return useReportingMutation(
    organizationSlug,
    ({ entries, action }: { entries: TimeEntry[]; action: 'submit' | 'confirm' }) =>
      action === 'submit'
        ? timeReportingApi.submitEntries(organizationSlug, month, entries.map(entryVersion))
        : timeReportingApi.confirmEntries(organizationSlug, month, entries.map(entryVersion)),
  );
}

export function useReviewTimeEntry(organizationSlug: string, entry: TimeEntry) {
  return useReportingMutation(organizationSlug, (decision: { reason?: string }) =>
    decision.reason === undefined
      ? timeReportingApi.approveEntry(organizationSlug, entryVersion(entry))
      : timeReportingApi.returnEntry(organizationSlug, entryVersion(entry), decision.reason),
  );
}

export function useApproveTimeEntries(organizationSlug: string) {
  return useReportingMutation(organizationSlug, (entries: EntryVersion[]) =>
    timeReportingApi.approveEntries(organizationSlug, entries),
  );
}

export function useOvertimeWeek(organizationSlug: string, date: string) {
  return useQuery({
    queryKey: [...useReportingKey(organizationSlug), 'overtime-week', date],
    queryFn: () => timeReportingApi.overtimeWeek(organizationSlug, date),
    meta: { errorDisplay: 'inline' },
  });
}

export function useRequestActualOvertime(organizationSlug: string, requestId: string) {
  return useReportingMutation(organizationSlug, (body: ActualOvertimeForm) =>
    timeReportingApi.requestActualOvertime(organizationSlug, requestId, body),
  );
}

export function useRequestAdvanceOvertime(organizationSlug: string, requestId: string) {
  return useReportingMutation(organizationSlug, (body: AdvanceOvertimeForm) =>
    timeReportingApi.requestAdvanceOvertime(organizationSlug, requestId, body),
  );
}

export function useOvertimeApprovals(organizationSlug: string, month: string) {
  return useQuery({
    queryKey: [...useReportingKey(organizationSlug), 'overtime-approvals', month],
    queryFn: () => timeReportingApi.overtimeApprovals(organizationSlug, month),
    meta: { errorDisplay: 'inline' },
  });
}

export function useDecideOvertime(organizationSlug: string, requestId: string) {
  return useReportingMutation(organizationSlug, (body: OvertimeDecision) =>
    timeReportingApi.decideOvertime(organizationSlug, requestId, body),
  );
}
