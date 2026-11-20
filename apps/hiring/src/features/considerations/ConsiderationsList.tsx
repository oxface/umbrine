import { screeningOutcomeKey } from './screening/api';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import { AddCandidateToOpening } from '../candidates/AddCandidateToOpening';
import { considerationsApi } from './api';
import type { components } from '@umbrine/api-client/schema';
type Row = components['schemas']['ConsiderationSummary'];
export function ConsiderationsList({
  organizationSlug,
  candidateSlug,
  openingSlug,
}: {
  organizationSlug: string;
  candidateSlug?: string;
  openingSlug?: string;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const list = useServerCollection();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: [
      'considerations',
      account.user.id,
      organizationSlug,
      candidateSlug,
      openingSlug,
      list.query,
    ],
    queryFn: () =>
      considerationsApi.list(organizationSlug, { ...list.query, candidateSlug, openingSlug }),
    enabled: permissions.canViewConsiderations,
    meta: { errorDisplay: 'inline' },
  });
  const title = openingSlug ? t(($) => $['candidate.title']) : t(($) => $['cases.title']);
  const columns: ColumnDef<typeof collectionTableFeatures, Row>[] = [
    {
      id: 'name',
      header: candidateSlug ? t(($) => $['openings.name']) : t(($) => $['candidate.name']),
      accessorFn: (row) =>
        candidateSlug
          ? row.openingName || t(($) => $['openings.untitled'])
          : row.candidateName || t(($) => $['candidate.untitled']),
    },
    {
      id: 'workflow',
      header: t(($) => $['workflow.title']),
      enableSorting: false,
      accessorFn: (row) =>
        row.workflowStage
          ? [row.workflowStage, row.workflowState].filter(Boolean).join(' · ')
          : '—',
    },
    {
      id: 'screening',
      header: t(($) => $['screening.title']),
      enableSorting: false,
      accessorFn: (row) => t(($) => $[screeningOutcomeKey(row.screeningOutcome)]),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: query.data?.items ?? [],
    columns,
    manualSorting: true,
    manualPagination: true,
    enableMultiSort: false,
    enableSortingRemoval: false,
    autoResetPageIndex: false,
    rowCount: Number(query.data?.totalCount ?? 0),
    getRowId: (row) => row.slug,
    state: { sorting: list.sorting, pagination: list.page },
    onSortingChange: list.setSorting,
  });
  if (!permissions.isPending && !permissions.canViewConsiderations)
    return <p>{t(($) => $['cases.accessNeeded'])}</p>;
  return (
    <section className="grid gap-4" aria-label={title}>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 text-base font-semibold">{title}</h2>
        {openingSlug && permissions.canMaintainConsiderations && (
          <AddCandidateToOpening organizationSlug={organizationSlug} openingSlug={openingSlug} />
        )}
      </div>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $['cases.visibility'])}</p>
      <div className="grid gap-3 sm:grid-cols-[1fr_12rem]">
        <TextField
          label={t(($) => $['cases.search'])}
          value={list.search}
          onChange={list.setSearch}
        />
        <FieldSelect
          label={t(($) => $['candidate.state'])}
          value={list.state || 'active'}
          onChange={list.setState}
          options={['active', 'archived', 'all'].map((value) => ({
            value,
            label: t(
              ($) =>
                $[
                  value === 'active'
                    ? 'record.active'
                    : value === 'archived'
                      ? 'record.archived'
                      : 'record.all'
                ],
            ),
          }))}
        />
      </div>
      <div className="overflow-hidden rounded-xl border border-border bg-card">
        <QueryContent state={query} loading={t(($) => $['cases.loading'])}>
          {(data) =>
            data.items.length ? (
              <CollectionResults
                table={table}
                label={t(($) => $['cases.title'])}
                identityColumn="name"
                recordLabel={(row) =>
                  candidateSlug
                    ? row.openingName || t(($) => $['openings.untitled'])
                    : row.candidateName || t(($) => $['candidate.untitled'])
                }
                recordLink={(row) => (
                  <Link
                    to="/organizations/$organizationSlug/considerations/$considerationSlug"
                    params={{ organizationSlug, considerationSlug: row.slug }}
                    search={openingSlug ? { from: 'opening' } : {}}
                  />
                )}
              />
            ) : (
              <p className="p-5">{t(($) => $['cases.empty'])}</p>
            )
          }
        </QueryContent>
        <CollectionPagination
          total={Number(query.data?.totalCount ?? 0)}
          {...list.page}
          onPageChange={list.setPageIndex}
          onPageSizeChange={list.setPageSize}
        />
      </div>
    </section>
  );
}
