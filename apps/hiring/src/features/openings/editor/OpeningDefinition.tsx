import { useState } from 'react';
import { PencilIcon, XIcon } from 'lucide-react';
import { Collapsible, CollapsibleContent } from '@umbrine/ui/components/collapsible';
import { useTranslation } from '@umbrine/i18n';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { FormattableMarkdownField } from '@umbrine/assistant';
import { useOpeningTextFormatting } from '../../shared/useHiringTextFormatting';
import { Button } from '@umbrine/ui/components/button';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { CriterionRevisionPicker } from '../../../shared/criteria/CriterionRevisionPicker';
import { OpeningTypePicker } from './OpeningTypePicker';
import { OpeningRequirement } from './OpeningRequirement';
import type { OpeningEditor } from './useOpeningEditor';
export function OpeningDefinition({
  organizationSlug,
  editor,
  canViewSources,
}: {
  organizationSlug: string;
  editor: OpeningEditor;
  canViewSources: boolean;
}) {
  const { t } = useTranslation('hiring');
  const [changingType, setChangingType] = useState(false);
  const formatText = useOpeningTextFormatting(organizationSlug, editor.record.slug);
  const content = editor.content;
  const source = editor.record.source;
  const unused = content.requirements.filter(
    (item) => !source.criteria.some((criterion) => criterion.criterionSlug === item.criterionSlug),
  );
  return (
    <section
      aria-label={t(($) => $['editor'])}
      className="grid min-w-0 gap-6 rounded-xl border border-border bg-card p-5 sm:p-7"
    >
      <div className="flex flex-wrap justify-between gap-3">
        <h2 className="m-0 text-base font-semibold">{t(($) => $['editor'])}</h2>
        {editor.editable && (
          <SaveStatus
            state={
              editor.error
                ? 'error'
                : editor.pending
                  ? 'saving'
                  : editor.dirty
                    ? 'unsaved'
                    : 'saved'
            }
          />
        )}
      </div>
      <ErrorMessage error={editor.error} />
      {editor.save.error && (
        <Button
          variant="outline"
          className="justify-self-start"
          disabled={editor.pending}
          onClick={editor.retry}
        >
          {t(($) => $['openings.retrySave'])}
        </Button>
      )}
      <editor.form.Field name="content.code">
        {(field) => (
          <FormTextField
            field={{
              name: field.name,
              state: { ...field.state, value: field.state.value ?? '' },
              handleChange: field.handleChange,
              handleBlur: field.handleBlur,
            }}
            label={t(($) => $['openings.code'])}
            description={t(($) => $['openings.codeHelp'])}
            disabled={!editor.editable}
            maxLength={100}
          />
        )}
      </editor.form.Field>
      <editor.form.Field name="content.name">
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['openings.name'])}
            disabled={!editor.editable}
            maxLength={200}
          />
        )}
      </editor.form.Field>
      <editor.form.Field name="content.description">
        {(field) => (
          <FormattableMarkdownField
            field={field}
            onFormat={formatText}
            formattingDisabled={editor.dirty || editor.pending || !!editor.error}
            label={t(($) => $['description'])}
            rows={4}
            maxLength={8000}
            disabled={!editor.editable}
          />
        )}
      </editor.form.Field>
      <editor.form.Field name="content.backgroundNotes">
        {(field) => (
          <FormattableMarkdownField
            field={field}
            onFormat={formatText}
            formattingDisabled={editor.dirty || editor.pending || !!editor.error}
            label={t(($) => $['context'])}
            description={t(($) => $['contextHelp'])}
            rows={4}
            maxLength={16000}
            disabled={!editor.editable}
          />
        )}
      </editor.form.Field>
      {!canViewSources && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['openings.sourceViewingRequired'])}
        </p>
      )}
      <div className="grid gap-3">
        <h3 className="m-0 text-sm font-semibold">{t(($) => $['openings.type'])}</h3>
        <div className="flex items-center gap-2">
          <p className="m-0 text-sm">
            {source.typeName
              ? `${source.typeName} · ${t(($) => $['revision'], { number: source.typeRevision ?? 0 })} · ${t(($) => $[source.typeIsPublished ? 'published' : 'draft'])}`
              : t(($) => $['openings.noType'])}
          </p>
          {editor.editable && content.openingType && (
            <Button
              variant="ghost"
              size="icon-sm"
              aria-label={t(
                ($) => $[changingType ? 'openings.cancelTypeChange' : 'openings.changeType'],
              )}
              title={t(
                ($) => $[changingType ? 'openings.cancelTypeChange' : 'openings.changeType'],
              )}
              disabled={editor.pending || !canViewSources}
              onClick={() => setChangingType((current) => !current)}
            >
              {changingType ? <XIcon aria-hidden="true" /> : <PencilIcon aria-hidden="true" />}
            </Button>
          )}
        </div>
        {editor.editable && (
          <Collapsible open={!content.openingType || changingType} onOpenChange={setChangingType}>
            <CollapsibleContent className="grid gap-3 data-open:pt-3">
              <OpeningTypePicker
                organizationSlug={organizationSlug}
                disabled={editor.pending || !canViewSources}
                onSelect={(openingType) => {
                  editor.update({ ...content, openingType });
                  setChangingType(false);
                }}
              />
              {content.openingType && (
                <Button
                  variant="ghost"
                  className="justify-self-start"
                  disabled={editor.pending || !canViewSources}
                  onClick={() => {
                    editor.update({ ...content, openingType: null });
                    setChangingType(false);
                  }}
                >
                  {t(($) => $['openings.clearType'])}
                </Button>
              )}
            </CollapsibleContent>
          </Collapsible>
        )}
      </div>
      <div className="grid gap-4">
        <h3 className="m-0 text-sm font-semibold">{t(($) => $['openings.requirements'])}</h3>
        <p className="m-0 text-xs text-muted-foreground">
          {t(($) => $['openings.requirementsHelp'])}
        </p>
        {source.criteria.map((criterion) => (
          <OpeningRequirement
            key={criterion.criterionSlug}
            source={criterion}
            organizationSlug={organizationSlug}
            disabled={!editor.editable}
            value={
              content.requirements.find(
                (item) => item.criterionSlug === criterion.criterionSlug,
              ) ?? {
                criterionSlug: criterion.criterionSlug,
                targetLevelKey: null,
                priority: null,
                assessmentNotes: '',
                isExcluded: false,
                revisionOverride: null,
              }
            }
            onChange={(value) =>
              editor.update({
                ...content,
                requirements: [
                  ...content.requirements.filter(
                    (item) => item.criterionSlug !== criterion.criterionSlug,
                  ),
                  value,
                ],
              })
            }
            selectedRevision={
              criterion.isInherited
                ? (content.requirements.find(
                    (item) => item.criterionSlug === criterion.criterionSlug,
                  )?.revisionOverride ?? criterion.revision)
                : (content.additionalCriteria.find(
                    (item) => item.criterionSlug === criterion.criterionSlug,
                  )?.revision ?? criterion.revision)
            }
            onRevisionChange={(revision) => editor.changeCriterionRevision(criterion, revision)}
            onResetRevision={() => editor.resetCriterionRevision(criterion.criterionSlug)}
            onRemove={() =>
              editor.update({
                ...content,
                additionalCriteria: content.additionalCriteria.filter(
                  (item) => item.criterionSlug !== criterion.criterionSlug,
                ),
                requirements: content.requirements.filter(
                  (item) => item.criterionSlug !== criterion.criterionSlug,
                ),
              })
            }
          />
        ))}
        {editor.editable && (
          <CriterionRevisionPicker
            organizationSlug={organizationSlug}
            selected={source.criteria.map((item) => ({
              criterionSlug: item.criterionSlug,
              revision: item.revision,
            }))}
            disabled={editor.pending || !canViewSources}
            onAdd={(reference) =>
              editor.update({
                ...content,
                additionalCriteria: [...content.additionalCriteria, reference],
              })
            }
          />
        )}
        {unused.length > 0 && (
          <aside className="grid gap-3 rounded-lg border border-border p-4">
            <p className="m-0 text-sm">{t(($) => $['openings.unused'])}</p>
            {unused.map((item) => (
              <div key={item.criterionSlug} className="flex flex-wrap items-center gap-3">
                <span className="text-sm">{item.criterionSlug}</span>
                {editor.editable && (
                  <Button
                    variant="ghost"
                    size="sm"
                    onClick={() =>
                      editor.update({
                        ...content,
                        requirements: content.requirements.filter(
                          (requirement) => requirement !== item,
                        ),
                      })
                    }
                  >
                    {t(($) => $['openings.remove'])}
                  </Button>
                )}
              </div>
            ))}
          </aside>
        )}
      </div>
    </section>
  );
}
