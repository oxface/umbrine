import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { FormattableMarkdownField } from '@umbrine/assistant';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { HiringSaveControls } from '../shared/HiringSaveControls';
import { useRecordEditor as useHiringRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { useCandidateTextFormatting } from '../shared/useHiringTextFormatting';
import { candidatesApi, type CandidateDetail } from './api';

export function CandidateSourcesEditor({
  organizationSlug,
  initial,
  editable,
}: {
  organizationSlug: string;
  initial: CandidateDetail;
  editable: boolean;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const formatText = useCandidateTextFormatting(organizationSlug, initial.slug);
  const editor = useHiringRecordEditor({
    initial,
    editable: editable && !initial.isArchived,
    queryKey: ['candidate', account.user.id, organizationSlug, initial.slug],
    historyKey: ['candidate-history', account.user.id, organizationSlug, initial.slug],
    valuesOf: (record: CandidateDetail) => ({ sources: record.sources }),
    saveRecord: (values, record) =>
      candidatesApi.saveSources(organizationSlug, initial.slug, {
        ...values,
        expectedVersion: record.version,
      }),
    loadRecord: () => candidatesApi.get(organizationSlug, initial.slug),
  });
  return (
    <Card>
      <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 text-base font-semibold">{t(($) => $['candidate.sources'])}</h2>
        {editor.editable && (
          <HiringSaveControls
            {...editor}
            error={editor.save.error ?? editor.reload.error}
            onRetry={editor.retry}
            onDiscard={() => editor.reload.mutate()}
          />
        )}
      </CardHeader>
      <CardContent className="grid gap-6">
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['candidate.sourcesHelp'])}</p>
        <ErrorMessage error={editor.save.error ?? editor.reload.error} />
        <editor.form.Field name="sources.cvText">
          {(field) => (
            <FormattableMarkdownField
              field={field}
              label={t(($) => $['cases.cv'])}
              onFormat={formatText}
              formattingDisabled={editor.dirty || editor.pending || !!editor.save.error}
              rows={12}
              maxLength={250000}
              disabled={!editor.editable}
            />
          )}
        </editor.form.Field>
        <editor.form.Field name="sources.backgroundNotes">
          {(field) => (
            <FormattableMarkdownField
              field={field}
              label={t(($) => $['candidate.backgroundNotes'])}
              description={t(($) => $['candidate.backgroundNotesHelp'])}
              onFormat={formatText}
              formattingDisabled={editor.dirty || editor.pending || !!editor.save.error}
              rows={6}
              maxLength={128000}
              disabled={!editor.editable}
            />
          )}
        </editor.form.Field>
      </CardContent>
    </Card>
  );
}
