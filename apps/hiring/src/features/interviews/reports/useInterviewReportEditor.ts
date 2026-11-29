import { useState } from 'react';
import { useAccount } from '@umbrine/auth';
import { useRecordEditor as useHiringRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { reportApi, type InterviewReport } from './api';

export function useInterviewReportEditor(organizationSlug: string, initial: InterviewReport) {
  const account = useAccount();
  const [reviewedSourceVersion, setReviewedSourceVersion] = useState(
    initial.isSourceChanged ? '' : initial.sourceVersion,
  );
  const sourcesReviewed =
    !initial.isSourceChanged || reviewedSourceVersion === initial.sourceVersion;
  const editor = useHiringRecordEditor({
    initial,
    editable: sourcesReviewed && initial.state === 'Draft',
    queryKey: ['interview-report', account.user.id, organizationSlug, initial.interviewSlug],
    historyKey: [
      'interview-report-history',
      account.user.id,
      organizationSlug,
      initial.interviewSlug,
    ],
    valuesOf: (record: InterviewReport) => ({
      content: record.content,
      impressionComment: record.impressionComment,
      overallRating: record.overallRating,
      sources: record.sources,
    }),
    saveRecord: (values, record) =>
      reportApi.save(organizationSlug, initial.interviewSlug, {
        ...values,
        expectedVersion: record.version,
        expectedSourceVersion: initial.sourceVersion,
      }),
    loadRecord: () => reportApi.get(organizationSlug, initial.interviewSlug),
  });
  return {
    ...editor,
    // Source polling must refresh review context without replacing unsaved assessment fields.
    record: {
      ...editor.record,
      sourceVersion: initial.sourceVersion,
      isSourceChanged: initial.isSourceChanged,
      notes: initial.notes,
      methods: initial.methods,
    },
    sourcesReviewed,
    reviewSources: () => setReviewedSourceVersion(initial.sourceVersion),
  };
}
export type InterviewReportEditor = ReturnType<typeof useInterviewReportEditor>;
