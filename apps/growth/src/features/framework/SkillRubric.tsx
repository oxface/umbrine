import { ArrowUpIcon, ArrowDownIcon, ListChecksIcon, PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { RecordWorkspace } from '@umbrine/ui/components/record-workspace';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { SkillContent } from './api';
import { SkillLevelEditor } from './SkillLevelEditor';
import { SkillLevelComparison } from './SkillLevelComparison';

export function SkillRubric({
  levels,
  update,
  editable,
}: {
  levels: SkillContent['levels'];
  update: (levels: SkillContent['levels']) => void;
  editable: boolean;
}) {
  const { t } = useTranslation('growth');
  const [selected, setSelected] = useState<string>();
  const [compare, setCompare] = useState(false);
  type Level = SkillContent['levels'][number];
  const move = (key: string, direction: -1 | 1) => {
    const next = [...levels];
    const index = next.findIndex((level) => level.key === key);
    const target = index + direction;
    if (target < 0 || target >= next.length) return;
    [next[index], next[target]] = [next[target], next[index]];
    update(next);
  };
  const columns: ColumnDef<typeof collectionTableFeatures, Level>[] = [
    { id: 'label', header: t(($) => $.level), accessorKey: 'label', enableSorting: false },
    {
      id: 'description',
      header: t(($) => $.levelDescription),
      accessorKey: 'description',
      enableSorting: false,
      cell: ({ row }) => (
        <span className="line-clamp-3 whitespace-pre-wrap">{row.original.description}</span>
      ),
    },
    {
      id: 'points',
      header: t(($) => $.points),
      accessorFn: (level) => level.points.length,
      enableSorting: false,
    },
    {
      id: 'cumulative',
      header: t(($) => $.cumulative),
      accessorFn: (level) => t(($) => $[level.includesLowerLevels ? 'yes' : 'no']),
      enableSorting: false,
    },
    {
      id: 'order',
      header: t(($) => $.order),
      enableSorting: false,
      cell: ({ row }) =>
        editable && (
          <div className="flex gap-1">
            <Button
              size="sm"
              variant="outline"
              disabled={levels[0].key === row.original.key}
              onClick={() => move(row.original.key, -1)}
            >
              <ArrowUpIcon aria-hidden="true" />
              {t(($) => $.moveUp)}
            </Button>
            <Button
              size="sm"
              variant="outline"
              disabled={levels.at(-1)?.key === row.original.key}
              onClick={() => move(row.original.key, 1)}
            >
              <ArrowDownIcon aria-hidden="true" />
              {t(($) => $.moveDown)}
            </Button>
          </div>
        ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: levels,
    columns,
    getRowId: (row) => row.key,
    manualPagination: true,
  });
  const selectedLevel = levels.find((level) => level.key === selected);
  return (
    <section className="space-y-4" aria-label={t(($) => $.rubric)}>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h3 className="m-0 text-sm font-semibold">{t(($) => $.rubric)}</h3>
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" aria-pressed={compare} onClick={() => setCompare(!compare)}>
            <ListChecksIcon aria-hidden="true" />
            {t(($) => $.compareLevels)}
          </Button>
          {editable && (
            <Button
              variant="outline"
              disabled={levels.length >= 20}
              onClick={() => {
                const key = crypto.randomUUID();
                update([
                  ...levels,
                  {
                    key,
                    label: t(($) => $.newLevel),
                    description: '',
                    points: [],
                    includesLowerLevels: true,
                    lowerLevelExceptions: '',
                  },
                ]);
                setSelected(key);
              }}
            >
              <PlusIcon aria-hidden="true" />
              {t(($) => $.addLevel)}
            </Button>
          )}
        </div>
      </div>
      {compare && <SkillLevelComparison levels={levels} />}
      <RecordWorkspace
        title={selectedLevel?.label || t(($) => $.level)}
        onClose={() => setSelected(undefined)}
        detail={
          selectedLevel && (
            <SkillLevelEditor
              levels={levels}
              update={update}
              editable={editable}
              levelKey={selectedLevel.key}
              onClose={() => setSelected(undefined)}
            />
          )
        }
      >
        <CollectionResults
          selectedRecordId={selected ?? undefined}
          table={table}
          label={t(($) => $.rubric)}
          identityColumn="label"
          recordLabel={(level) => level.label || t(($) => $.level)}
          onOpenRecord={(level) => setSelected(level.key)}
        />
      </RecordWorkspace>
    </section>
  );
}
