import { useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useRevisionEditor as useHiringRevisionEditor } from '@umbrine/ui/hooks/use-revision-editor';
import { api, type Criterion, type Draft } from '../api';

export function useCriterionEditor(
  organizationSlug: string,
  initial: Criterion,
  canMaintain: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const editor = useHiringRevisionEditor({
    initial,
    editable: canMaintain && initial.draft !== null,
    queryKey: ['criterion', account.user.id, organizationSlug, initial.slug],
    historyKey: ['criterion-history', account.user.id, organizationSlug, initial.slug],
    valuesOf: (record: Criterion) => {
      const revision = record.draft ?? record.published!;
      return { content: revision.content, context: revision.context };
    },
    saveRecord: (values, record) =>
      api.saveDraft(organizationSlug, initial.slug, { ...values, expectedVersion: record.version }),
    loadRecord: () => api.get(organizationSlug, initial.slug),
    publishRecord: (record) => api.publish(organizationSlug, initial.slug, record.version),
    reviseRecord: (record) => api.revise(organizationSlug, initial.slug, record.version),
    onSaved: () =>
      client.invalidateQueries({ queryKey: ['criteria', account.user.id, organizationSlug] }),
  });
  return {
    ...editor,
    content: editor.values.content,
    context: editor.values.context,
    update: (content: Draft) => editor.form.setFieldValue('content', content),
    updateContext: (context: string) => editor.form.setFieldValue('context', context),
  };
}
export type CriterionEditor = ReturnType<typeof useCriterionEditor>;
