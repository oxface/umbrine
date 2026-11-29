import { useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useRevisionEditor as useHiringRevisionEditor } from '@umbrine/ui/hooks/use-revision-editor';
import { api, type ContentItem, type Draft } from '../api';

export function useInterviewContentEditor(
  organizationSlug: string,
  initial: ContentItem,
  canMaintain: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const editor = useHiringRevisionEditor({
    initial,
    editable: canMaintain && !initial.isArchived && initial.draft !== null,
    queryKey: ['interview-content', account.user.id, organizationSlug, initial.slug],
    historyKey: ['interview-content-history', account.user.id, organizationSlug, initial.slug],
    valuesOf: (record: ContentItem) => {
      const revision = record.draft ?? record.published!;
      return { content: revision.content, context: revision.context };
    },
    saveRecord: (values, record) =>
      api.saveDraft(organizationSlug, initial.slug, { ...values, expectedVersion: record.version }),
    loadRecord: () => api.get(organizationSlug, initial.slug),
    publishRecord: (record) =>
      api.publish(organizationSlug, initial.slug, record.version, record.sourceVersion),
    reviseRecord: (record) => api.revise(organizationSlug, initial.slug, record.version),
    onSaved: () =>
      client.invalidateQueries({
        queryKey: ['interview-content-list', account.user.id, organizationSlug],
      }),
  });
  return {
    ...editor,
    content: editor.values.content,
    context: editor.values.context,
    update: (content: Draft) => editor.form.setFieldValue('content', content),
    updateContext: (context: string) => editor.form.setFieldValue('context', context),
  };
}
export type InterviewContentEditor = ReturnType<typeof useInterviewContentEditor>;
