import { useAccount } from '@umbrine/auth';
import { useQueryClient } from '@tanstack/react-query';
import { useRecordEditor as useHiringRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { briefApi, type CandidateBrief } from './api';
export function useCandidateBriefEditor(
  organizationSlug: string,
  initial: CandidateBrief,
  editable: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const editor = useHiringRecordEditor({
    initial,
    editable,
    queryKey: ['candidate-brief', account.user.id, organizationSlug, initial.considerationSlug],
    historyKey: [
      'consideration-history',
      account.user.id,
      organizationSlug,
      initial.considerationSlug,
    ],
    valuesOf: (record: CandidateBrief) => ({ content: record.content }),
    saveRecord: (values, record) =>
      briefApi.save(organizationSlug, initial.considerationSlug, {
        ...values,
        expectedVersion: record.version,
        expectedSourceVersion: record.sourceVersion,
      }),
    loadRecord: () => briefApi.get(organizationSlug, initial.considerationSlug),
    onSaved: () =>
      Promise.all(
        ['consideration', 'screening-decision'].map((key) =>
          client.invalidateQueries({
            queryKey: [key, account.user.id, organizationSlug, initial.considerationSlug],
          }),
        ),
      ),
  });
  return { ...editor, content: editor.values.content };
}
export type CandidateBriefEditor = ReturnType<typeof useCandidateBriefEditor>;
