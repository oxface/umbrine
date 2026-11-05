import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { PlusIcon } from 'lucide-react';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { Input } from '@umbrine/ui/components/input';
import { Button } from '@umbrine/ui/components/button';
import { preparationApi, type PreparationMaterial } from './api';

export function PreparationMaterialPicker({
  organizationSlug,
  considerationSlug,
  sectionKey,
  personId,
  selectedSlugs,
  onSelect,
}: {
  organizationSlug: string;
  considerationSlug: string;
  sectionKey: string;
  personId: string;
  selectedSlugs: string[];
  onSelect: (material: PreparationMaterial) => void;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const list = useServerCollection();
  const query = useQuery({
    queryKey: [
      'preparation-materials',
      account.user.id,
      organizationSlug,
      considerationSlug,
      sectionKey,
      personId,
      list.query,
    ],
    queryFn: () =>
      preparationApi.materials(
        organizationSlug,
        considerationSlug,
        sectionKey,
        personId,
        list.page.pageIndex,
        list.page.pageSize,
        list.query.search ?? '',
      ),
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, PreparationMaterial>[] = [
    { id: 'name', header: t(($) => $['interviewPreparation.materialName']), accessorKey: 'name' },
    {
      id: 'kind',
      header: t(($) => $['content.kind']),
      accessorFn: (row) => t(($) => $[`content.kind.${row.kind}`]),
    },
    {
      id: 'context',
      header: t(($) => $['interviewPreparation.technology']),
      accessorFn: (row) => row.technologyContext ?? '',
    },
    {
      id: 'minutes',
      header: t(($) => $['interviewPreparation.minutes']),
      accessorFn: (row) => row.estimatedMinutes ?? t(($) => $['interviewPreparation.unknown']),
    },
    {
      id: 'add',
      header: '',
      cell: ({ row }) => (
        <Button
          variant="outline"
          size="sm"
          disabled={selectedSlugs.includes(row.original.slug)}
          onClick={() => onSelect(row.original)}
        >
          <PlusIcon aria-hidden="true" />
          {t(($) => $['interviewPreparation.addMaterial'])}
        </Button>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: query.data?.items ?? [],
    columns,
    manualPagination: true,
    manualSorting: true,
    defaultColumn: { enableSorting: false },
    getRowId: (row) => `${row.slug}:${row.revision}`,
  });
  return (
    <div className="grid min-w-0 gap-4">
      <Input
        aria-label={t(($) => $['interviewPreparation.findMaterial'])}
        placeholder={t(($) => $['interviewPreparation.findMaterial'])}
        value={list.search}
        onChange={(event) => list.setSearch(event.target.value)}
      />
      <QueryContent state={query} loading={t(($) => $['interviewPreparation.loading'])}>
        {(result) =>
          result.items.length ? (
            <CollectionResults
              table={table}
              label={t(($) => $['interviewPreparation.materials'])}
              identityColumn="name"
              recordLabel={(row) => row.name}
            />
          ) : (
            <p className="m-0 text-sm text-muted-foreground">
              {t(($) => $['interviewPreparation.noMaterial'])}
            </p>
          )
        }
      </QueryContent>
      <CollectionPagination
        total={Number(query.data?.totalCount ?? 0)}
        pageIndex={list.page.pageIndex}
        pageSize={list.page.pageSize}
        onPageChange={list.setPageIndex}
        onPageSizeChange={list.setPageSize}
      />
    </div>
  );
}
