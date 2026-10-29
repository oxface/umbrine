import { Link } from '@tanstack/react-router';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { Criterion } from '../api';

type PublishedRevision = Criterion['publishedRevisions'][number];

export function CriterionRevisions({
  organizationSlug,
  record,
}: {
  organizationSlug: string;
  record: Criterion;
}) {
  const { t } = useTranslation('hiring');
  const locale = useLocale();
  const params = (revision: PublishedRevision) => ({
    organizationSlug,
    criterionSlug: record.slug,
    revisionNumber: String(revision.number),
  });
  const title = (revision: PublishedRevision) =>
    t(($) => $['revision'], { number: revision.number });
  const columns: ColumnDef<typeof collectionTableFeatures, PublishedRevision>[] = [
    {
      id: 'revision',
      header: t(($) => $['revisionColumn']),
      accessorFn: (revision) => Number(revision.number),
      cell: ({ row }) => title(row.original),
    },
    {
      id: 'name',
      header: t(($) => $['name']),
      accessorKey: 'name',
      cell: ({ row }) => (
        <span className="block whitespace-normal wrap-break-word">{row.original.name}</span>
      ),
    },
    {
      id: 'publishedAt',
      header: t(($) => $['publishedAt']),
      accessorFn: (revision) => revision.publishedAt ?? '',
      cell: ({ row }) =>
        row.original.publishedAt ? (
          <time dateTime={row.original.publishedAt}>
            {formatDateTime(row.original.publishedAt, undefined, locale)}
          </time>
        ) : (
          t(($) => $['publicationDateUnavailable'])
        ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: record.publishedRevisions,
    columns,
    getRowId: (revision) => String(revision.number),
    initialState: { sorting: [{ id: 'revision', desc: true }] },
    enableMultiSort: false,
    enableSortingRemoval: false,
    manualPagination: true,
  });

  return (
    <div className="min-w-0 overflow-hidden rounded-xl border border-border bg-card">
      {record.publishedRevisions.length ? (
        <CollectionResults
          table={table}
          label={t(($) => $['revisions'])}
          identityColumn="revision"
          recordLabel={title}
          recordLink={(revision) => (
            <Link
              to="/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber"
              params={params(revision)}
            />
          )}
        />
      ) : (
        <p className="m-0 p-5 text-sm text-muted-foreground">
          {t(($) => $['noPublishedRevisions'])}
        </p>
      )}
    </div>
  );
}
