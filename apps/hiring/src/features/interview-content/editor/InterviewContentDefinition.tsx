import { RefreshCwIcon } from 'lucide-react';
import { InterviewContentMetadataFields } from './InterviewContentMetadataFields';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { CriterionRevisionPicker } from '@/shared/criteria/CriterionRevisionPicker';
import { InterviewContentCriterion } from './InterviewContentCriterion';
import type { InterviewContentEditor } from './useInterviewContentEditor';
export function InterviewContentDefinition({
  organizationSlug,
  editor,
}: {
  organizationSlug: string;
  editor: InterviewContentEditor;
}) {
  const { t } = useTranslation('hiring');
  const guidance = [
    { key: 'concepts', label: t(($) => $['content.concepts']) },
    { key: 'positiveSignals', label: t(($) => $['content.positiveSignals']) },
    { key: 'redFlags', label: t(($) => $['content.redFlags']) },
    { key: 'followUps', label: t(($) => $['content.followUps']) },
  ] as const;
  return (
    <Card className="min-w-0" role="region" aria-label={t(($) => $['editor'])}>
      <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 text-base font-semibold">{t(($) => $['editor'])}</h2>
        {editor.editable && (
          <SaveStatus
            state={
              editor.save.error
                ? 'error'
                : editor.save.isPending
                  ? 'saving'
                  : editor.dirty
                    ? 'unsaved'
                    : 'saved'
            }
          />
        )}
      </CardHeader>
      <CardContent className="grid gap-6">
        <ErrorMessage error={editor.save.error} />
        {editor.save.error && (
          <Button variant="outline" onClick={editor.retry}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['saveAgain'])}
          </Button>
        )}
        <FieldSelect
          label={t(($) => $['content.kind'])}
          value={editor.content.kind}
          options={[
            { value: 'Question', label: t(($) => $['content.kind.Question']) },
            { value: 'PracticalExercise', label: t(($) => $['content.kind.PracticalExercise']) },
          ]}
          disabled={!editor.editable}
          onChange={(kind) =>
            editor.update({ ...editor.content, kind: kind as typeof editor.content.kind })
          }
        />
        <editor.form.Field name="content.text.name">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['content.name'])}
              disabled={!editor.editable}
              maxLength={200}
            />
          )}
        </editor.form.Field>
        <editor.form.Field name="content.text.prompt">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['content.prompt'])}
              description={t(($) => $['content.promptHelp'])}
              disabled={!editor.editable}
              rows={6}
              maxLength={64000}
            />
          )}
        </editor.form.Field>
        <InterviewContentMetadataFields editor={editor} />
        <section className="grid gap-5" aria-label={t(($) => $['content.guidance'])}>
          <h3 className="m-0 text-sm font-semibold">{t(($) => $['content.guidance'])}</h3>
          {guidance.map((item) => (
            <editor.form.Field key={item.key} name={`content.text.${item.key}`}>
              {(field) => (
                <FormTextField
                  field={field}
                  label={item.label}
                  disabled={!editor.editable}
                  rows={3}
                  maxLength={64000}
                />
              )}
            </editor.form.Field>
          ))}
        </section>
        <editor.form.Field name="context">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['context'])}
              description={t(($) => $['contextHelp'])}
              disabled={!editor.editable}
              rows={4}
              maxLength={128000}
            />
          )}
        </editor.form.Field>
        <section className="grid gap-5" aria-label={t(($) => $['content.criteria'])}>
          <h3 className="m-0 text-sm font-semibold">{t(($) => $['content.criteria'])}</h3>
          <p className="m-0 text-sm text-muted-foreground">{t(($) => $['content.criteriaHelp'])}</p>
          {editor.content.criteria.map((reference) => (
            <InterviewContentCriterion
              key={reference.criterionSlug}
              organizationSlug={organizationSlug}
              reference={reference}
              disabled={!editor.editable}
              onChange={(replacement) =>
                editor.update({
                  ...editor.content,
                  criteria: editor.content.criteria.map((previous) =>
                    previous.criterionSlug === reference.criterionSlug ? replacement : previous,
                  ),
                })
              }
              onRemove={() =>
                editor.update({
                  ...editor.content,
                  criteria: editor.content.criteria.filter(
                    (previous) => previous.criterionSlug !== reference.criterionSlug,
                  ),
                })
              }
            />
          ))}
          {editor.editable && (
            <CriterionRevisionPicker
              organizationSlug={organizationSlug}
              selected={editor.content.criteria}
              disabled={editor.pending}
              onAdd={(reference) =>
                editor.update({
                  ...editor.content,
                  criteria: [...editor.content.criteria, { ...reference, levelGuidance: [] }],
                })
              }
            />
          )}
        </section>
      </CardContent>
    </Card>
  );
}
