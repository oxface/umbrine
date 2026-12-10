import { useAccount } from '@umbrine/auth';
import { useRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { blueprintApi, type Blueprint, type BlueprintContent } from './api';

export function useOpeningBlueprintEditor(
  organizationSlug: string,
  initial: Blueprint,
  editable: boolean,
) {
  const account = useAccount();
  const scope = [account.user.id, organizationSlug, initial.openingSlug];
  const editor = useRecordEditor({
    initial,
    editable,
    queryKey: ['opening-blueprint', ...scope],
    historyKey: ['opening-blueprint-history', ...scope],
    valuesOf: ({ content, context }: Blueprint) => ({ content, context }),
    saveRecord: (values, record) =>
      blueprintApi.save(organizationSlug, initial.openingSlug, {
        ...values,
        expectedVersion: record.version,
        expectedSourceVersion: record.sourceVersion,
      }),
    loadRecord: () => blueprintApi.get(organizationSlug, initial.openingSlug),
  });

  return {
    ...editor,
    ...editor.values,
    update: (content: BlueprintContent) => editor.form.setFieldValue('content', content),
  };
}

export type OpeningBlueprintEditor = ReturnType<typeof useOpeningBlueprintEditor>;
