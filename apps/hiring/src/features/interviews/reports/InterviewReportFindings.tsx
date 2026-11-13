import { Trash2Icon } from 'lucide-react';
import { RecordWorkspace } from '@umbrine/ui/components/record-workspace';
import { useState } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { InterviewCriterionDetails } from '../InterviewMaterialDetails';
import { selectedReportSources } from './report-sources';
import type { InterviewReportContent } from './api';
import type { InterviewReportEditor } from './useInterviewReportEditor';

type Finding = InterviewReportContent['findings'][number];
export function InterviewReportFindings({ editor }: { editor: InterviewReportEditor }) {
  const { t } = useTranslation('hiring');
  const [selected, setSelected] = useState<string | null>(null);
  const criteria = editor.record.interview.criteria;
  const findings = editor.values.content.findings;
  const criterionOf = (slug: string) => criteria.find((item) => item.slug === slug);
  const columns: ColumnDef<typeof collectionTableFeatures, Finding>[] = [
    {
      id: 'criterion',
      header: t(($) => $['report.criterion']),
      accessorFn: (row) => criterionOf(row.criterionSlug)?.content.name ?? row.criterionSlug,
      enableSorting: false,
    },
    {
      id: 'level',
      header: t(($) => $['report.level']),
      accessorFn: (row) =>
        row.levelKey == null
          ? t(($) => $['report.unassessed'])
          : (criterionOf(row.criterionSlug)?.content.levels.find(
              (level) => level.key === row.levelKey,
            )?.label ?? row.levelKey),
      enableSorting: false,
    },
    {
      id: 'evidence',
      header: t(($) => $['report.evidence']),
      accessorFn: (row) =>
        t(($) => $[row.evidence.trim() ? 'report.recorded' : 'report.notRecorded']),
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: findings,
    columns,
    getRowId: (row) => row.criterionSlug,
    manualPagination: true,
  });
  const index = findings.findIndex((item) => item.criterionSlug === selected);
  const finding = findings[index];
  const criterion = finding && criterionOf(finding.criterionSlug);
  const sources = selectedReportSources(editor);
  return (
    <div className="grid min-w-0 gap-5">
      <RecordWorkspace
        title={criterion?.content.name || t(($) => $['report.criterion'])}
        onClose={() => setSelected(null)}
        detail={
          finding &&
          criterion && (
            <section
              className="grid gap-5 rounded-lg border border-border p-4"
              aria-label={criterion.content.name}
            >
              <h3 className="m-0 text-base font-medium">{criterion.content.name}</h3>
              <InterviewCriterionDetails criterion={criterion} />
              <editor.form.Field name={`content.findings[${index}].levelKey`}>
                {(field) => (
                  <FieldSelect
                    label={t(($) => $['report.level'])}
                    value={field.state.value == null ? 'unassessed' : `level:${field.state.value}`}
                    disabled={!editor.editable}
                    options={[
                      { value: 'unassessed', label: t(($) => $['report.unassessed']) },
                      ...criterion.content.levels.map((level) => ({
                        value: `level:${level.key}`,
                        label: level.label,
                      })),
                    ]}
                    onChange={(value) =>
                      field.handleChange(value === 'unassessed' ? null : value.slice(6))
                    }
                  />
                )}
              </editor.form.Field>
              <p className="m-0 text-xs text-muted-foreground">
                {t(($) => $['report.unassessedHelp'])}
              </p>
              <editor.form.Field name={`content.findings[${index}].evidence`}>
                {(field) => (
                  <FormTextField
                    field={field}
                    label={t(($) => $['report.evidence'])}
                    rows={4}
                    maxLength={16000}
                    disabled={!editor.editable}
                  />
                )}
              </editor.form.Field>
              <editor.form.Field name={`content.findings[${index}].comment`}>
                {(field) => (
                  <FormTextField
                    field={field}
                    label={t(($) => $['report.comment'])}
                    rows={4}
                    maxLength={16000}
                    disabled={!editor.editable}
                  />
                )}
              </editor.form.Field>
              <editor.form.Field name={`content.findings[${index}].requirementGap`}>
                {(field) => (
                  <FormTextField
                    field={{
                      name: field.name,
                      state: { value: field.state.value ?? '', meta: field.state.meta },
                      handleBlur: field.handleBlur,
                      handleChange: (value) => field.handleChange(value || null),
                    }}
                    label={t(($) => $['report.requirementGap'])}
                    description={t(($) => $['report.requirementGapHelp'])}
                    rows={3}
                    maxLength={8000}
                    disabled={!editor.editable}
                  />
                )}
              </editor.form.Field>
              <editor.form.Field name={`content.findings[${index}].sourceKeys`}>
                {(field) => (
                  <fieldset className="grid gap-3">
                    <legend className="mb-3 text-sm font-medium">
                      {t(($) => $['report.sourceReferences'])}
                    </legend>
                    {sources.map((source, sourceIndex) => (
                      <label key={source.key} className="flex items-start gap-3 text-sm">
                        <Checkbox
                          checked={field.state.value.includes(source.key)}
                          disabled={!editor.editable}
                          onCheckedChange={(checked) =>
                            field.handleChange(
                              checked
                                ? [...field.state.value, source.key]
                                : field.state.value.filter((key) => key !== source.key),
                            )
                          }
                        />
                        <span>
                          {t(($) => $['report.source'], { number: sourceIndex + 1 })}:{' '}
                          {source.text.slice(0, 160)}
                        </span>
                      </label>
                    ))}
                    {field.state.value.some(
                      (key) => !sources.some((source) => source.key === key),
                    ) && (
                      <div role="status" className="grid justify-items-start gap-2">
                        <p className="m-0 text-sm text-muted-foreground">
                          {t(($) => $['report.missingCitation'])}
                        </p>
                        <Button
                          size="sm"
                          variant="outline"
                          disabled={!editor.editable}
                          onClick={() =>
                            field.handleChange(
                              field.state.value.filter((key) =>
                                sources.some((source) => source.key === key),
                              ),
                            )
                          }
                        >
                          <Trash2Icon aria-hidden="true" />
                          {t(($) => $['report.removeMissingCitations'])}
                        </Button>
                      </div>
                    )}
                  </fieldset>
                )}
              </editor.form.Field>
            </section>
          )
        }
      >
        {' '}
        <CollectionResults
          selectedRecordId={selected ?? undefined}
          table={table}
          label={t(($) => $['report.criterion'])}
          identityColumn="criterion"
          recordLabel={(row) => criterionOf(row.criterionSlug)?.content.name ?? row.criterionSlug}
          onOpenRecord={(row) => setSelected(row.criterionSlug)}
        />
      </RecordWorkspace>
    </div>
  );
}
