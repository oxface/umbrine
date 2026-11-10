import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { reportApi, type InterviewReport } from './api';
import type { InterviewReportEditor } from './useInterviewReportEditor';

export function useInterviewReportLifecycle(
  organizationSlug: string,
  editor: InterviewReportEditor,
) {
  const account = useAccount();
  const client = useQueryClient();
  const onSuccess = async (report: InterviewReport) => {
    // Lifecycle changes keep content unchanged; acknowledging must preserve edits made while history refetches.
    await editor.acknowledgeSavedRecord(report);
    await Promise.all([
      client.invalidateQueries({
        queryKey: [
          'interview-published-reports',
          account.user.id,
          organizationSlug,
          report.interviewSlug,
        ],
      }),
      client.invalidateQueries({
        queryKey: [
          'interview-report-completions',
          account.user.id,
          organizationSlug,
          report.interviewSlug,
        ],
      }),
      client.invalidateQueries({
        queryKey: [
          'interview-report-conversation',
          account.user.id,
          organizationSlug,
          report.interviewSlug,
        ],
      }),
    ]);
  };
  const complete = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      reportApi.complete(organizationSlug, editor.record.interviewSlug, {
        expectedVersion: editor.record.version,
        reviewedSourceVersion: editor.record.sourceVersion,
      }),
    onSuccess,
  });
  const revise = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      reportApi.startRevision(organizationSlug, editor.record.interviewSlug, {
        expectedVersion: editor.record.version,
      }),
    onSuccess,
  });
  const pending = complete.isPending || revise.isPending;
  useUnsavedChanges(pending);
  return { complete, revise, pending, error: complete.error ?? revise.error };
}
