import { useState } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { PaperclipIcon } from 'lucide-react';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { TextField } from '@umbrine/ui/components/text-field';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import type { FindingDraft } from './api';
type Point = { value: string; label: string };
export function RequirementFindings({
  points,
  findings,
  evidence,
  disabled,
  onChange,
}: {
  points: Point[];
  findings: FindingDraft[];
  evidence: Point[];
  disabled: boolean;
  onChange: (value: FindingDraft[]) => void;
}) {
  const { t } = useTranslation('objectiveReviews');
  const [selected, setSelected] = useState<string | null>(null);
  const get = (point: Point): FindingDraft =>
    findings.find(
      (finding) => finding.requirement && JSON.stringify(finding.requirement) === point.value,
    ) ?? {
      requirement: JSON.parse(point.value),
      customRequirement: '',
      outcome: 'NotAssessed',
      explanation: '',
      evidenceKeys: [],
    };
  const update = (point: Point, finding: FindingDraft) =>
    onChange([
      ...findings.filter(
        (item) => !item.requirement || JSON.stringify(item.requirement) !== point.value,
      ),
      finding,
    ]);
  const columns: ColumnDef<typeof collectionTableFeatures, Point>[] = [
    {
      id: 'requirement',
      header: t(($) => $.requirement),
      accessorKey: 'label',
      enableSorting: false,
    },
    {
      id: 'outcome',
      header: t(($) => $.outcome),
      enableSorting: false,
      cell: ({ row }) => (
        <FieldSelect
          label={`${t(($) => $.outcome)}: ${row.original.label}`}
          labelHidden
          value={get(row.original).outcome}
          disabled={disabled}
          options={(['NotAssessed', 'Demonstrated', 'Gap'] as const).map((value) => ({
            value,
            label: t(($) => $[value]),
          }))}
          onChange={(value) =>
            update(row.original, {
              ...get(row.original),
              outcome: value as FindingDraft['outcome'],
            })
          }
        />
      ),
    },
    {
      id: 'comment',
      header: t(($) => $.findingExplanation),
      enableSorting: false,
      cell: ({ row }) => (
        <TextField
          label={`${t(($) => $.findingExplanation)}: ${row.original.label}`}
          labelHidden
          value={get(row.original).explanation}
          rows={2}
          maxLength={16000}
          disabled={disabled}
          onChange={(value) => update(row.original, { ...get(row.original), explanation: value })}
        />
      ),
    },
    {
      id: 'evidence',
      header: t(($) => $.evidence),
      enableSorting: false,
      cell: ({ row }) => (
        <Button variant="outline" size="sm" onClick={() => setSelected(row.original.value)}>
          <PaperclipIcon aria-hidden="true" />
          {t(($) => $.evidenceCount, { count: get(row.original).evidenceKeys.length })}
        </Button>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: points,
    getRowId: (point) => point.value,
    manualPagination: true,
    manualSorting: true,
  });
  const point = points.find((item) => item.value === selected);
  return (
    <>
      <div className="overflow-hidden rounded-lg border border-border">
        <CollectionResults
          table={table}
          label={t(($) => $.findings)}
          identityColumn="requirement"
          recordLabel={(item) => item.label}
        />
      </div>
      {point && (
        <RecordPanel
          guardClose={false}
          title={t(($) => $.evidence)}
          onClose={() => setSelected(null)}
        >
          <div className="space-y-4">
            <p className="text-sm">{point.label}</p>
            {!evidence.length && <p>{t(($) => $.noEvidence)}</p>}
            {evidence.map((item) => (
              <label className="flex items-start gap-3 text-sm" key={item.value}>
                <Checkbox
                  disabled={disabled}
                  checked={get(point).evidenceKeys.includes(item.value)}
                  onCheckedChange={(checked) =>
                    update(point, {
                      ...get(point),
                      evidenceKeys: checked
                        ? [...get(point).evidenceKeys, item.value]
                        : get(point).evidenceKeys.filter((key) => key !== item.value),
                    })
                  }
                />
                <span>{item.label}</span>
              </label>
            ))}
          </div>
        </RecordPanel>
      )}
    </>
  );
}
