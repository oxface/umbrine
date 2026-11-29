import { useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useRevisionEditor as useHiringRevisionEditor } from '@umbrine/ui/hooks/use-revision-editor';
import { openingTypesApi, type OpeningType, type OpeningTypeDraft } from '../api';

export function useOpeningTypeEditor(
  organizationSlug: string,
  initial: OpeningType,
  canMaintain: boolean,
) {
  const account = useAccount();
  const client = useQueryClient();
  const editor = useHiringRevisionEditor({
    initial,
    editable: canMaintain && initial.draft !== null,
    queryKey: ['opening-type', account.user.id, organizationSlug, initial.slug],
    historyKey: ['opening-type-history', account.user.id, organizationSlug, initial.slug],
    valuesOf: (record: OpeningType) => ({
      content: (record.draft ?? record.published!).content,
    }),
    saveRecord: (values, record) =>
      openingTypesApi.saveDraft(organizationSlug, initial.slug, {
        ...values,
        expectedVersion: record.version,
      }),
    loadRecord: () => openingTypesApi.get(organizationSlug, initial.slug),
    publishRecord: (record) =>
      openingTypesApi.publish(organizationSlug, initial.slug, record.version),
    reviseRecord: (record) =>
      openingTypesApi.revise(organizationSlug, initial.slug, record.version),
    onSaved: () =>
      client.invalidateQueries({ queryKey: ['opening-types', account.user.id, organizationSlug] }),
  });
  return {
    ...editor,
    content: editor.values.content,
    update: (content: OpeningTypeDraft) => editor.form.setFieldValue('content', content),
  };
}
export type OpeningTypeEditor = ReturnType<typeof useOpeningTypeEditor>;
