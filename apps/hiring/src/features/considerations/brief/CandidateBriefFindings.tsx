import { RecordWorkspace } from '@umbrine/ui/components/record-workspace';
import { candidateBriefSources } from './candidate-brief-sources';
import { useEffect, useRef, useState } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { PlusIcon, Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import {
  Combobox,
  ComboboxInput,
  ComboboxContent,
  ComboboxList,
  ComboboxItem,
  ComboboxEmpty,
} from '@umbrine/ui/components/combobox';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import type { CandidateBriefEditor } from './useCandidateBriefEditor';
import type { CandidateBriefContent, CandidateBrief } from './api';
import { CandidateBriefWarningEditor } from './CandidateBriefWarningEditor';
type Finding = CandidateBriefContent['findings'][number];
type Criterion = CandidateBrief['opening']['source']['criteria'][number];
export function CandidateBriefFindings({
  editor,
  selected,
  onSelectedChange: setSelected,
}: {
  editor: CandidateBriefEditor;
  selected: string | null;
  onSelectedChange: (slug: string | null) => void;
}) {
  const { t } = useTranslation('hiring');
  const findingElement = useRef<HTMLElement>(null);
  useEffect(() => {
    if (selected) {
      findingElement.current?.focus({ preventScroll: true });
      findingElement.current?.scrollIntoView({ block: 'start', behavior: 'smooth' });
    }
  }, [selected]);
  const [addition, setAddition] = useState<Criterion | null>(null);
  const findings = editor.content.findings;
  const index = findings.findIndex((f) => f.criterionSlug === selected);
  const finding = findings[index];
  const name = (slug: string) =>
    editor.record.opening.source.criteria.find((c) => c.criterionSlug === slug)?.content.name ??
    slug;
  const available = editor.record.opening.source.criteria.filter(
    (c) =>
      !findings.some((f) => f.criterionSlug === c.criterionSlug) &&
      !editor.record.opening.draft.requirements.some(
        (r) => r.criterionSlug === c.criterionSlug && r.isExcluded,
      ),
  );
  const columns: ColumnDef<typeof collectionTableFeatures, Finding>[] = [
    {
      id: 'criterion',
      header: t(($) => $['brief.area']),
      accessorFn: (row) => name(row.criterionSlug),
      enableSorting: false,
    },
    {
      id: 'evidence',
      header: t(($) => $['brief.evidence']),
      accessorFn: (row) =>
        t(($) => $[row.evidence.trim() ? 'brief.recorded' : 'brief.notRecorded']),
      enableSorting: false,
    },
    {
      id: 'verify',
      header: t(($) => $['brief.verify']),
      accessorFn: (row) =>
        t(($) => $[row.toVerify.trim() ? 'brief.recorded' : 'brief.notRecorded']),
      enableSorting: false,
    },
    {
      id: 'warnings',
      header: t(($) => $['brief.warnings']),
      accessorFn: (row) => row.warnings.length,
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
  return (
    <section className="grid min-w-0 gap-4">
      <h3 className="m-0 text-sm font-semibold">{t(($) => $['brief.findings'])}</h3>
      <RecordWorkspace
        title={finding ? name(finding.criterionSlug) : t(($) => $['brief.findings'])}
        onClose={() => setSelected(null)}
        detail={
          finding && (
            <section
              ref={findingElement}
              tabIndex={-1}
              className="grid gap-4 rounded-lg border border-border p-4 outline-none focus-visible:ring-2 focus-visible:ring-ring"
            >
              <div className="flex items-start justify-between gap-3">
                <h4 className="m-0 text-sm font-semibold">{name(finding.criterionSlug)}</h4>
                {editor.editable && (
                  <Button
                    variant="ghost"
                    size="icon-sm"
                    aria-label={t(($) => $['brief.removeFinding'])}
                    onClick={() => {
                      editor.form.setFieldValue(
                        'content.findings',
                        findings.filter((_, i) => i !== index),
                      );
                      setSelected(null);
                    }}
                  >
                    <Trash2Icon aria-hidden="true" />
                  </Button>
                )}
              </div>
              <TextField
                rows={4}
                label={t(($) => $['brief.evidence'])}
                value={finding.evidence}
                disabled={!editor.editable}
                onChange={(value) =>
                  editor.form.setFieldValue(`content.findings[${index}].evidence`, value)
                }
              />
              <TextField
                rows={4}
                label={t(($) => $['brief.verify'])}
                value={finding.toVerify}
                disabled={!editor.editable}
                onChange={(value) =>
                  editor.form.setFieldValue(`content.findings[${index}].toVerify`, value)
                }
              />
              <div className="flex flex-wrap gap-4">
                {candidateBriefSources.map(({ key: source, field, label }) => (
                  <label key={source} className="flex min-h-10 items-center gap-2 text-sm">
                    <Checkbox
                      disabled={
                        !editor.editable ||
                        (!finding.sourceKeys.includes(source) &&
                          !editor.record.context[field].trim())
                      }
                      checked={finding.sourceKeys.includes(source)}
                      onCheckedChange={(checked) =>
                        editor.form.setFieldValue(
                          `content.findings[${index}].sourceKeys`,
                          checked
                            ? [...finding.sourceKeys, source]
                            : finding.sourceKeys.filter((key) => key !== source),
                        )
                      }
                    />
                    {t(($) => $[label])}
                  </label>
                ))}
              </div>
              <CandidateBriefWarningEditor editor={editor} findingIndex={index} />
            </section>
          )
        }
      >
        {' '}
        {findings.length > 0 && (
          <div className="overflow-hidden rounded-lg border border-border">
            <CollectionResults
              selectedRecordId={selected ?? undefined}
              table={table}
              label={t(($) => $['brief.findings'])}
              identityColumn="criterion"
              recordLabel={(row) => name(row.criterionSlug)}
              onOpenRecord={(row) => setSelected(row.criterionSlug)}
            />
          </div>
        )}
        {editor.editable && available.length > 0 && (
          <div className="grid min-w-0 gap-3 sm:grid-cols-[1fr_auto] sm:items-end">
            <Combobox<Criterion>
              items={available}
              value={addition}
              itemToStringLabel={(c) => c.content.name}
              isItemEqualToValue={(a, b) => a.criterionSlug === b.criterionSlug}
              onValueChange={setAddition}
            >
              <ComboboxInput aria-label={t(($) => $['brief.addArea'])} />
              <ComboboxContent>
                <ComboboxEmpty>{t(($) => $['brief.noAreas'])}</ComboboxEmpty>
                <ComboboxList>
                  {(item: Criterion) => (
                    <ComboboxItem key={item.criterionSlug} value={item}>
                      {item.content.name}
                    </ComboboxItem>
                  )}
                </ComboboxList>
              </ComboboxContent>
            </Combobox>
            <Button
              variant="outline"
              disabled={!addition}
              onClick={() => {
                if (!addition) return;
                editor.form.setFieldValue('content.findings', [
                  ...findings,
                  {
                    criterionSlug: addition.criterionSlug,
                    evidence: '',
                    toVerify: '',
                    sourceKeys: [],
                    warnings: [],
                  },
                ]);
                setSelected(addition.criterionSlug);
                setAddition(null);
              }}
            >
              <PlusIcon aria-hidden="true" />
              {t(($) => $['brief.addFinding'])}
            </Button>
          </div>
        )}
      </RecordWorkspace>
    </section>
  );
}
