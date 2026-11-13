import { RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Button } from '@umbrine/ui/components/button';
import { MinutesField } from '@umbrine/ui/components/minutes-field';
import { OpeningBlueprintReload } from './OpeningBlueprintReload';
import { OpeningBlueprintSections } from './OpeningBlueprintSections';
import type { OpeningBlueprintEditor } from './useOpeningBlueprintEditor';
const warningKeys = {
  'budget-unknown': 'blueprint.warning.budgetUnknown',
  'sections-empty': 'blueprint.warning.sectionsEmpty',
  'title-missing': 'blueprint.warning.titleMissing',
  'responsibility-missing': 'blueprint.warning.responsibilityMissing',
  'section-budget-unknown': 'blueprint.warning.sectionBudgetUnknown',
  'criterion-unavailable': 'blueprint.warning.criterionUnavailable',
  'criterion-uncovered': 'blueprint.warning.criterionUncovered',
  'budget-exceeded': 'blueprint.warning.budgetExceeded',
  'budget-unallocated': 'blueprint.warning.budgetUnallocated',
} as const;
export function OpeningBlueprintDefinition({ editor }: { editor: OpeningBlueprintEditor }) {
  const { t } = useTranslation('hiring');
  return (
    <Card className="min-w-0" role="region" aria-label={t(($) => $['blueprint.plan'])}>
      <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 text-base font-semibold">{t(($) => $['blueprint.plan'])}</h2>
        {editor.editable && (
          <div className="ml-auto flex flex-wrap items-center gap-2">
            <SaveStatus
              state={
                editor.save.error
                  ? 'error'
                  : editor.save.isPending
                    ? 'saving'
                    : editor.dirty
                      ? 'unsaved'
                      : Number(editor.record.version) === 0
                        ? 'unsaved'
                        : 'saved'
              }
            />
            <OpeningBlueprintReload editor={editor} />
          </div>
        )}
      </CardHeader>
      <CardContent className="grid min-w-0 gap-6">
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['blueprint.help'])}</p>
        <ErrorMessage error={editor.save.error ?? editor.reload.error} />
        {editor.save.error && (
          <Button variant="outline" onClick={editor.retry}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['saveAgain'])}
          </Button>
        )}
        {editor.record.isSourceChanged && (
          <p role="status" className="m-0 rounded-lg border border-border bg-muted p-3 text-sm">
            {t(($) => $['blueprint.sourceChanged'])}
          </p>
        )}
        <editor.form.Field name="content.name">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['blueprint.name'])}
              maxLength={200}
              disabled={!editor.editable}
            />
          )}
        </editor.form.Field>
        <editor.form.Field name="content.description">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['blueprint.description'])}
              maxLength={16000}
              rows={3}
              disabled={!editor.editable}
            />
          )}
        </editor.form.Field>
        <MinutesField
          label={t(($) => $['blueprint.totalBudget'])}
          value={editor.content.totalMinutes}
          onChange={(totalMinutes) => editor.update({ ...editor.content, totalMinutes })}
          disabled={!editor.editable}
        />
        <editor.form.Field name="context">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['context'])}
              description={t(($) => $['contextHelp'])}
              maxLength={128000}
              rows={3}
              disabled={!editor.editable}
            />
          )}
        </editor.form.Field>
        <OpeningBlueprintSections editor={editor} />
        <section
          aria-label={t(($) => $['blueprint.budgetReview'])}
          className="grid gap-3 rounded-lg bg-muted p-4"
        >
          <h3 className="m-0 text-sm font-semibold">{t(($) => $['blueprint.budgetReview'])}</h3>
          {editor.dirty && (
            <p className="m-0 text-xs text-muted-foreground">
              {t(($) => $['blueprint.analysisPending'])}
            </p>
          )}
          <p className="m-0 text-sm">
            {t(($) => $['blueprint.allocation'], {
              minutes: editor.record.analysis.allocatedMinutes,
              unknown: editor.record.analysis.unknownSections,
            })}
          </p>
          {editor.record.analysis.warnings.map((warning, index) => (
            <p role="status" key={index} className="m-0 text-sm">
              {warning.code in warningKeys
                ? t(($) => $[warningKeys[warning.code as keyof typeof warningKeys]])
                : warning.code}
              {warning.sectionKey
                ? ` · ${editor.content.sections.find((s) => s.key === warning.sectionKey)?.title || t(($) => $['blueprint.untitled'])}`
                : ''}
              {warning.criterionSlug
                ? ` · ${editor.record.opening.source.criteria.find((c) => c.criterionSlug === warning.criterionSlug)?.content.name ?? warning.criterionSlug}`
                : ''}
            </p>
          ))}
          {editor.record.analysis.timeline
            .filter((timing) => timing.isHandoff)
            .map((timing) => (
              <p key={timing.sectionKey} className="m-0 text-sm">
                {t(
                  ($) =>
                    $[
                      timing.startsAtMinute == null
                        ? 'blueprint.handoffUnknown'
                        : 'blueprint.handoff'
                    ],
                  {
                    minute: timing.startsAtMinute ?? t(($) => $['blueprint.unknown']),
                    role:
                      editor.content.sections.find((s) => s.key === timing.sectionKey)
                        ?.responsibility ?? '',
                  },
                )}
              </p>
            ))}
          <p className="m-0 text-xs text-muted-foreground">{t(($) => $['blueprint.advisory'])}</p>
        </section>
      </CardContent>
    </Card>
  );
}
