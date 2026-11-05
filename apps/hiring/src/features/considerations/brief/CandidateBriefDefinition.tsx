import { CandidateBriefFindings } from './CandidateBriefFindings';
import { useState } from 'react';
import { CandidateBriefWarningsSummary } from './CandidateBriefWarningsSummary';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { HiringSaveControls } from '../../shared/HiringSaveControls';
import type { CandidateBriefEditor } from './useCandidateBriefEditor';
export function CandidateBriefDefinition({ editor }: { editor: CandidateBriefEditor }) {
  const { t } = useTranslation('hiring');
  const [selectedFinding, setSelectedFinding] = useState<string | null>(null);
  return (
    <Card className="min-w-0" role="region" aria-label={t(($) => $['brief.definition'])}>
      <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 text-base font-semibold">{t(($) => $['brief.title'])}</h2>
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
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['brief.help'])}</p>
        <ErrorMessage error={editor.save.error ?? editor.reload.error} />
        {editor.record.isSourceChanged && (
          <p role="status" className="m-0 rounded-lg bg-muted p-3 text-sm">
            {t(($) => $['brief.stale'])}
          </p>
        )}
        <editor.form.Field name="content.summary">
          {(field) => (
            <FormTextField
              field={field}
              rows={5}
              label={t(($) => $['brief.summary'])}
              disabled={!editor.editable}
            />
          )}
        </editor.form.Field>
        <CandidateBriefWarningsSummary
          content={editor.content}
          opening={editor.record.opening}
          context={editor.record.context}
          onOpenFinding={setSelectedFinding}
        />
        <CandidateBriefFindings
          editor={editor}
          selected={selectedFinding}
          onSelectedChange={setSelectedFinding}
        />
      </CardContent>
    </Card>
  );
}
