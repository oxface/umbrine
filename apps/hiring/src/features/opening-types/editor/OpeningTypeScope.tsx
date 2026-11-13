import { PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useQueries } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { RecordWorkspace } from '@umbrine/ui/components/record-workspace';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { Empty, EmptyTitle } from '@umbrine/ui/components/empty';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { api } from '../../criteria/api';
import { CriterionScopeItem } from './CriterionScopeItem';
import { CriterionRevisionPicker } from '@/shared/criteria/CriterionRevisionPicker';
import type { OpeningTypeEditor } from './useOpeningTypeEditor';

export function OpeningTypeScope({
  organizationSlug,
  editor,
  canViewCriteria,
}: {
  organizationSlug: string;
  editor: OpeningTypeEditor;
  canViewCriteria: boolean;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const [selected, setSelected] = useState<string>();
  const [adding, setAdding] = useState(false);
  const { content, update, editable } = editor;
  const queries = useQueries({
    queries: content.criteria.map((reference) => ({
      queryKey: [
        'criterion-revision',
        account.user.id,
        organizationSlug,
        reference.criterionSlug,
        String(reference.revision),
      ],
      queryFn: () =>
        api.getRevision(organizationSlug, reference.criterionSlug, Number(reference.revision)),
      enabled: canViewCriteria,
      refetchInterval: (query: { state: { data?: { isPublished: boolean } } }) =>
        query.state.data?.isPublished === false ? 10000 : false,
      meta: { errorDisplay: 'inline' },
    })),
  });
  const rows = content.criteria.map((reference, index) => ({
    ...reference,
    name: queries[index].data?.content.name || reference.criterionSlug,
    published: queries[index].data?.isPublished,
  }));
  type Row = (typeof rows)[number];
  const columns: ColumnDef<typeof collectionTableFeatures, Row>[] = [
    {
      id: 'name',
      header: t(($) => $['report.criterion']),
      accessorKey: 'name',
      enableSorting: false,
    },
    {
      id: 'revision',
      header: t(($) => $['requirements.revision']),
      accessorFn: (row) => String(row.revision),
      enableSorting: false,
    },
    {
      id: 'state',
      header: t(($) => $['requirements.state']),
      enableSorting: false,
      cell: ({ row }) =>
        row.original.published !== undefined && (
          <Badge variant="outline">
            {t(($) => $[row.original.published ? 'published' : 'draft'])}
          </Badge>
        ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: rows,
    columns,
    getRowId: (row) => row.criterionSlug,
    manualPagination: true,
  });
  const index = content.criteria.findIndex((reference) => reference.criterionSlug === selected);
  const reference = content.criteria[index];
  const move = (direction: number) => {
    const target = index + direction;
    if (target < 0 || target >= content.criteria.length) return;
    const criteria = [...content.criteria];
    [criteria[index], criteria[target]] = [criteria[target], criteria[index]];
    update({ ...content, criteria });
  };
  return (
    <section className="space-y-4" aria-label={t(($) => $['types.scope'])}>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h3 className="m-0 text-base font-semibold">{t(($) => $['types.scope'])}</h3>
        {editable && canViewCriteria && (
          <Button
            variant="outline"
            disabled={content.criteria.length >= 100}
            onClick={() => setAdding(true)}
          >
            <PlusIcon aria-hidden="true" />
            {t(($) => $['types.pick'])}
          </Button>
        )}
      </div>
      <p className="text-sm text-muted-foreground">{t(($) => $['types.scopeHelp'])}</p>
      <ErrorMessage error={queries.find((query) => query.error)?.error ?? null} />
      <RecordWorkspace
        title={rows[index]?.name || t(($) => $['types.scope'])}
        onClose={() => setSelected(undefined)}
        detail={
          reference &&
          canViewCriteria && (
            <CriterionScopeItem
              key={reference.criterionSlug}
              organizationSlug={organizationSlug}
              reference={reference}
              canChangeReference={editable}
              first={index === 0}
              last={index === content.criteria.length - 1}
              onChange={(revision) =>
                update({
                  ...content,
                  criteria: content.criteria.map((item, position) =>
                    position === index ? { ...item, revision } : item,
                  ),
                })
              }
              onMove={move}
              onRemove={() => {
                update({
                  ...content,
                  criteria: content.criteria.filter(
                    (item) => item.criterionSlug !== reference.criterionSlug,
                  ),
                });
                setSelected(undefined);
              }}
            />
          )
        }
      >
        {rows.length ? (
          <CollectionResults
            selectedRecordId={selected ?? undefined}
            table={table}
            label={t(($) => $['types.scope'])}
            identityColumn="name"
            recordLabel={(row) => row.name}
            onOpenRecord={canViewCriteria ? (row) => setSelected(row.criterionSlug) : undefined}
          />
        ) : (
          <Empty>
            <EmptyTitle>{t(($) => $['types.noSelection'])}</EmptyTitle>
          </Empty>
        )}
      </RecordWorkspace>
      {!canViewCriteria && <p className="text-sm">{t(($) => $['types.criteriaPermission'])}</p>}
      {adding && editable && canViewCriteria && (
        <RecordPanel title={t(($) => $['types.pick'])} onClose={() => setAdding(false)}>
          <CriterionRevisionPicker
            organizationSlug={organizationSlug}
            selected={content.criteria}
            disabled={content.criteria.length >= 100}
            onAdd={(value) => {
              update({ ...content, criteria: [...content.criteria, value] });
              setAdding(false);
              setSelected(value.criterionSlug);
            }}
          />
        </RecordPanel>
      )}
    </section>
  );
}
