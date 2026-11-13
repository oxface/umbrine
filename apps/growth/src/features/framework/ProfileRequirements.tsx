import { Trash2Icon, PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useQueries } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Empty, EmptyTitle } from '@umbrine/ui/components/empty';
import { Alert, AlertDescription } from '@umbrine/ui/components/alert';
import { api, type ProfileContent } from './api';
import { ProfileRequirementPicker } from './ProfileRequirementPicker';

type Requirement = ProfileContent['requirements'][number];
export function ProfileRequirements({
  organizationSlug,
  requirements,
  editable,
  onChange,
}: {
  organizationSlug: string;
  requirements: Requirement[];
  editable: boolean;
  onChange: (value: Requirement[]) => void;
}) {
  const { t } = useTranslation('growth');
  const account = useAccount();
  const [selected, setSelected] = useState<string>();
  const [initial, setInitial] = useState<Requirement>();
  const sources = useQueries({
    queries: requirements.map((requirement) => ({
      queryKey: [
        'growth-skill-revision',
        account.user.id,
        organizationSlug,
        requirement.skillSlug,
        Number(requirement.revision),
      ],
      queryFn: () =>
        api.skillRevision(organizationSlug, requirement.skillSlug, Number(requirement.revision)),
      meta: { errorDisplay: 'inline' },
    })),
  });
  const rows = requirements.map((requirement, index) => ({
    ...requirement,
    name: sources[index].data?.content.name || requirement.skillSlug,
    level:
      sources[index].data?.content.levels.find((level) => level.key === requirement.levelKey)
        ?.label ?? requirement.levelKey,
    error: sources[index].error,
  }));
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
      <ErrorMessage error={sources.find((source) => source.error)?.error ?? null} />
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
            onAdd={(requirement) => {
              if (stale) return;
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
