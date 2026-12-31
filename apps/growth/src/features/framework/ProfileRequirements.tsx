import { Trash2Icon, PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { Button } from '@umbrine/ui/components/button';
import { Empty, EmptyTitle } from '@umbrine/ui/components/empty';
import { Alert, AlertDescription } from '@umbrine/ui/components/alert';
import type { ProfileContent, ProfileRequirementDetail } from './api';
import { ProfileRequirementPicker } from './ProfileRequirementPicker';

type Requirement = ProfileContent['requirements'][number];
const requirementKey = (requirement: Requirement) =>
  `${requirement.skillSlug}:${Number(requirement.revision)}:${requirement.levelKey}`;

/** Shows pinned requirements with server-resolved names and labels; it never reads skill revisions per row. */
export function ProfileRequirements({
  organizationSlug,
  requirements,
  labels,
  editable,
  onChange,
}: {
  organizationSlug: string;
  requirements: Requirement[];
  labels: ProfileRequirementDetail[];
  editable: boolean;
  onChange: (value: Requirement[]) => void;
}) {
  const { t } = useTranslation('growth');
  const [selected, setSelected] = useState<string>();
  const [initial, setInitial] = useState<Requirement>();
  // A newly picked row shows the revision the picker already loaded until a save response resolves it.
  const [picked, setPicked] = useState<ProfileRequirementDetail[]>([]);
  const resolved = new Map(
    [...picked, ...labels].map((detail) => [requirementKey(detail), detail] as const),
  );
  const rows = requirements.map((requirement) => {
    const detail = resolved.get(requirementKey(requirement));
    return {
      ...requirement,
      name: detail?.skillName || requirement.skillSlug,
      level: detail?.levelLabel ?? requirement.levelKey,
    };
  });
  type Row = (typeof rows)[number];
  const columns: ColumnDef<typeof collectionTableFeatures, Row>[] = [
    { id: 'name', header: t(($) => $.name), accessorKey: 'name', enableSorting: false },
    {
      id: 'revision',
      header: t(($) => $.selectRevision),
      accessorFn: (row) => String(row.revision),
      enableSorting: false,
    },
    { id: 'level', header: t(($) => $.level), accessorKey: 'level', enableSorting: false },
    ...(editable
      ? [
          {
            id: 'actions',
            header: t(($) => $.tagActions),
            enableSorting: false,
            cell: ({ row }) =>
              editable && (
                <Button
                  variant="outline"
                  onClick={() =>
                    onChange(
                      requirements.filter((item) => item.skillSlug !== row.original.skillSlug),
                    )
                  }
                >
                  <Trash2Icon aria-hidden="true" />
                  {t(($) => $.removeRequirement)}
                </Button>
              ),
          } satisfies ColumnDef<typeof collectionTableFeatures, Row>,
        ]
      : []),
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: rows,
    columns,
    getRowId: (row) => row.skillSlug,
    manualPagination: true,
  });
  const current = requirements.find((item) => item.skillSlug === selected);
  const stale =
    !!initial &&
    (!current ||
      Number(current.revision) !== Number(initial.revision) ||
      current.levelKey !== initial.levelKey);
  return (
    <section className="space-y-4" aria-label={t(($) => $.requirements)}>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h3 className="m-0 text-sm font-semibold">{t(($) => $.requirements)}</h3>
        {editable && (
          <Button
            variant="outline"
            onClick={() => {
              setInitial(undefined);
              setSelected('new');
            }}
          >
            <PlusIcon aria-hidden="true" />
            {t(($) => $.addSkillAction)}
          </Button>
        )}
      </div>
      {rows.length ? (
        <CollectionResults
          selectedRecordId={selected ?? undefined}
          table={table}
          label={t(($) => $.requirements)}
          identityColumn="name"
          recordLabel={(row) => row.name}
          onOpenRecord={
            editable
              ? (row) => {
                  setInitial({
                    skillSlug: row.skillSlug,
                    revision: row.revision,
                    levelKey: row.levelKey,
                  });
                  setSelected(row.skillSlug);
                }
              : undefined
          }
        />
      ) : (
        <Empty>
          <EmptyTitle>{t(($) => $.noRequirements)}</EmptyTitle>
        </Empty>
      )}
      {selected && editable && (
        <RecordPanel
          title={t(($) => $[initial ? 'editRequirement' : 'addRequirement'])}
          onClose={() => setSelected(undefined)}
        >
          {stale && (
            <Alert role="status">
              <AlertDescription>{t(($) => $.requirementChanged)}</AlertDescription>
            </Alert>
          )}
          <ProfileRequirementPicker
            key={selected}
            organizationSlug={organizationSlug}
            initial={initial}
            disabled={stale}
            requirements={requirements.filter((item) => item.skillSlug !== initial?.skillSlug)}
            onAdd={(detail) => {
              if (stale) return;
              const requirement = {
                skillSlug: detail.skillSlug,
                revision: detail.revision,
                levelKey: detail.levelKey,
              };
              setPicked((current) => [...current, detail]);
              onChange(
                initial
                  ? requirements.map((item) =>
                      item.skillSlug === initial.skillSlug ? requirement : item,
                    )
                  : [...requirements, requirement],
              );
              setSelected(undefined);
            }}
          />
        </RecordPanel>
      )}
    </section>
  );
}
