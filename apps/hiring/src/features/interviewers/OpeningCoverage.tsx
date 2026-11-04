import { useState } from 'react';
import { useTable, type ColumnDef, type SortingState } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { CriterionCoverage, PoolMember } from './api';

export function OpeningCoverage({
  coverage,
  members,
}: {
  coverage: CriterionCoverage[];
  members: PoolMember[];
}) {
  const { t } = useTranslation('hiring');
  const [gapsOnly, setGapsOnly] = useState(false);
  const [sorting, setSorting] = useState<SortingState>([]);
  const [pagination, setPagination] = useState({ pageIndex: 0, pageSize: 10 });
  const gaps = coverage.filter((row) => row.interviewerIds.length === 0).length;
  const rows = gapsOnly ? coverage.filter((row) => row.interviewerIds.length === 0) : coverage;
  const columns: ColumnDef<typeof collectionTableFeatures, CriterionCoverage>[] = [
    {
      id: 'name',
      header: t(($) => $['pool.criterion']),
      accessorFn: (row) => row.name || row.criterionSlug,
    },
    {
      id: 'target',
      header: t(($) => $['openings.target']),
      accessorFn: (row) => row.targetLevel ?? t(($) => $['openings.noTarget']),
    },
    {
      id: 'priority',
      header: t(($) => $['openings.priority']),
      accessorFn: (row) => {
        const priority = row.priority;
        return priority
          ? t(($) => $[`openings.priority.${priority}`])
          : t(($) => $['openings.unspecified']);
      },
    },
    {
      id: 'interviewers',
      header: t(($) => $['pool.coveredBy']),
      enableSorting: false,
      accessorFn: (row) =>
        row.interviewerIds
          .map((id) => members.find((member) => member.personId === id)?.displayName ?? id)
          .join(', '),
      cell: ({ row }) => (
        <div className="flex max-w-sm flex-col items-start gap-2 whitespace-normal wrap-break-word">
          {row.original.interviewerIds.length ? (
            row.original.interviewerIds
              .map((id) => {
                const member = members.find((candidate) => candidate.personId === id);
                const expertise = member?.expertise.criteria.find(
                  (item) => item.qualification.criterionSlug === row.original.criterionSlug,
                );
                const context = expertise?.qualification.technologyContext;
                return `${member?.displayName ?? id} · ${context || t(($) => $['technology.unspecified'])}`;
              })
              .join(', ')
          ) : (
            <Badge variant="outline">{t(($) => $['pool.gap'])}</Badge>
          )}
          {row.original.reviewRequiredIds.length > 0 && (
            <Badge variant="outline">{t(($) => $['registry.needsReview'])}</Badge>
          )}
          {row.original.reviewRequiredIds.map((id) => {
            const member = members.find((item) => item.personId === id);
            const qualification = member?.expertise.criteria.find(
              (item) => item.qualification.criterionSlug === row.original.criterionSlug,
            )?.qualification;
            return (
              <p key={id} className="m-0 text-xs text-muted-foreground">
                {qualification && Number(qualification.revision) !== Number(row.original.revision)
                  ? t(($) => $['registry.revisionMismatch'], {
                      name: member?.displayName ?? id,
                      qualifiedRevision: qualification.revision,
                      openingRevision: row.original.revision,
                    })
                  : t(($) => $['registry.rubricMismatch'], { name: member?.displayName ?? id })}
              </p>
            );
          })}
        </div>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: rows,
    columns,
    getRowId: (row) => row.criterionSlug,
    state: { sorting, pagination },
    onSortingChange: setSorting,
    onPaginationChange: setPagination,
  });
  return (
    <section aria-label={t(($) => $['pool.coverage'])} className="grid min-w-0 gap-4">
      <div className="space-y-2">
        <h2 className="m-0 text-base font-semibold">{t(($) => $['pool.coverage'])}</h2>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['pool.coverageHelp'])}</p>
      </div>
      {coverage.length === 0 ? (
        <p className="text-sm text-muted-foreground">{t(($) => $['pool.noScope'])}</p>
      ) : (
        <>
          <div className="flex flex-wrap items-center justify-between gap-3">
            <p role="status" className="m-0 text-sm">
              {gaps ? t(($) => $['pool.gaps'], { count: gaps }) : t(($) => $['pool.allCovered'])}
            </p>
            <label className="flex min-h-11 items-center gap-2 text-sm">
              <Checkbox
                checked={gapsOnly}
                onCheckedChange={(checked) => {
                  setGapsOnly(checked);
                  setPagination((previous) => ({ ...previous, pageIndex: 0 }));
                }}
              />
              {t(($) => $['pool.showGaps'])}
            </label>
          </div>
          <div className="overflow-hidden rounded-xl border border-border bg-card">
            <CollectionResults
              table={table}
              label={t(($) => $['pool.coverage'])}
              identityColumn="name"
              recordLabel={(row) => row.name || row.criterionSlug}
            />
            <CollectionPagination
              total={rows.length}
              {...pagination}
              onPageChange={(pageIndex) =>
                setPagination((previous) => ({ ...previous, pageIndex }))
              }
              onPageSizeChange={(pageSize) => setPagination({ pageIndex: 0, pageSize })}
            />
          </div>
        </>
      )}
    </section>
  );
}
