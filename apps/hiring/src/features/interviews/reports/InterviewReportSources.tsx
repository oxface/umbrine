import { Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent, CardHeader, CardTitle } from '@umbrine/ui/components/card';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { Markdown } from '@umbrine/ui/components/markdown';
import { InterviewGuidancePanel } from '../InterviewMaterialDetails';
import type { InterviewReportEditor } from './useInterviewReportEditor';

export function InterviewReportSources({ editor }: { editor: InterviewReportEditor }) {
  const { t } = useTranslation('hiring');
  return (
    <Card role="region" aria-label={t(($) => $['report.sources'])}>
      <CardHeader>
        <CardTitle>{t(($) => $['report.sources'])}</CardTitle>
      </CardHeader>
      <CardContent className="grid gap-5">
        <InterviewGuidancePanel title={t(($) => $['report.summaryMethod'])}>
          <p className="text-sm">{t(($) => $['report.summaryMethodHelp'])}</p>
          <Markdown>{editor.record.methods.organizationInstructions}</Markdown>
          <Markdown>{editor.record.methods.personalInstructions}</Markdown>
        </InterviewGuidancePanel>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['report.sourcesHelp'])}</p>
        <editor.form.Field name="sources.includeGeneralNotes">
          {(field) => (
            <label className="flex items-center gap-3">
              <Checkbox
                checked={field.state.value}
                disabled={!editor.editable}
                onCheckedChange={(value) => field.handleChange(value === true)}
              />
              {t(($) => $['report.generalNotes'])}
            </label>
          )}
        </editor.form.Field>
        {editor.record.notes.generalNotes && (
          <InterviewGuidancePanel title={t(($) => $['report.generalNotes'])}>
            <Markdown>{editor.record.notes.generalNotes}</Markdown>
          </InterviewGuidancePanel>
        )}
        <editor.form.Field name="sources.evidenceIds">
          {(field) => (
            <div className="grid max-h-80 gap-4 overflow-y-auto">
              {field.state.value.some(
                (id) => !editor.record.notes.evidence.some((note) => note.id === id),
              ) && (
                <div role="status" className="grid justify-items-start gap-2">
                  <p className="m-0 text-sm text-muted-foreground">
                    {t(($) => $['report.removedSources'])}
                  </p>
                  <Button
                    size="sm"
                    variant="outline"
                    disabled={!editor.editable}
                    onClick={() =>
                      field.handleChange(
                        field.state.value.filter((id) =>
                          editor.record.notes.evidence.some((note) => note.id === id),
                        ),
                      )
                    }
                  >
                    <Trash2Icon aria-hidden="true" />
                    {t(($) => $['report.removeMissingSources'])}
                  </Button>
                </div>
              )}
              {editor.record.notes.evidence.map((note, index) => (
                <div key={note.id} className="grid gap-2 rounded-lg border border-border p-3">
                  <label className="flex items-center gap-3">
                    <Checkbox
                      checked={field.state.value.includes(note.id)}
                      disabled={!editor.editable}
                      onCheckedChange={(checked) =>
                        field.handleChange(
                          checked
                            ? [...field.state.value, note.id]
                            : field.state.value.filter((id) => id !== note.id),
                        )
                      }
                    />
                    {t(($) => $['report.observation'], { number: index + 1 })}
                  </label>
                  <Markdown>{note.text}</Markdown>
                </div>
              ))}
            </div>
          )}
        </editor.form.Field>
        <editor.form.Field name="sources.transcriptText">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['report.transcript'])}
              description={t(($) => $['report.transcriptHelp'])}
              className="[&_textarea]:max-h-64 [&_textarea]:field-sizing-fixed [&_textarea]:overflow-y-auto"
              rows={5}
              maxLength={128000}
              disabled={!editor.editable}
            />
          )}
        </editor.form.Field>
      </CardContent>
    </Card>
  );
}
