import { useTable, type ColumnDef } from '@tanstack/react-table';
import { formatDateTime, formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { ProjectReviewExceptionRow } from './review-oversight-query';

export function ReviewOversightTable({
  projects,
  asOf,
}: {
  projects: ProjectReviewExceptionRow[];
  asOf: string;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const relativeTime = new Intl.RelativeTimeFormat(locale);
  const referenceTime = Date.parse(asOf);
  const columns: ColumnDef<typeof collectionTableFeatures, ProjectReviewExceptionRow>[] = [
    {
      accessorKey: 'projectName',
      header: t(($) => $.project),
      cell: ({ row }) => (
        <span className="font-medium wrap-break-word">{row.original.projectName}</span>
      ),
    },
    {
      id: 'reviewers',
      header: t(($) => $.availableReviewers),
      cell: ({ row }) => {
        const { missingReviewer, primaryReviewer, substituteReviewer } = row.original;
        if (missingReviewer)
          return <Badge variant="destructive">{t(($) => $.missingReviewer)}</Badge>;

        return (
          <dl className="m-0 grid gap-1 wrap-break-word">
            {primaryReviewer && (
              <div className="flex flex-wrap items-baseline gap-x-2">
                <dt className="text-xs text-muted-foreground">{t(($) => $.primaryReviewer)}</dt>
                <dd className="m-0">{primaryReviewer}</dd>
              </div>
            )}
            {substituteReviewer && (
              <div className="flex flex-wrap items-baseline gap-x-2">
                <dt className="text-xs text-muted-foreground">{t(($) => $.substituteReviewer)}</dt>
                <dd className="m-0">{substituteReviewer}</dd>
              </div>
            )}
          </dl>
        );
      },
    },
    {
      accessorKey: 'pendingEntries',
      header: t(($) => $.pendingApprovals),
      cell: ({ row }) => (
        <span className="tabular-nums">
          {formatNumber(Number(row.original.pendingEntries), locale)}
        </span>
      ),
    },
    {
      id: 'oldest',
      header: t(($) => $.oldestPendingSubmission),
      cell: ({ row }) => {
        const submittedAt = row.original.oldestSubmittedAt;
        if (!submittedAt) return '—';

        const minutes = Math.max(0, Math.floor((referenceTime - Date.parse(submittedAt)) / 60_000));
        let age: string = t(($) => $.submittedJustNow);
        if (minutes >= 1440) age = relativeTime.format(-Math.floor(minutes / 1440), 'day');
        else if (minutes >= 60) age = relativeTime.format(-Math.floor(minutes / 60), 'hour');
        else if (minutes > 0) age = relativeTime.format(-minutes, 'minute');

        return (
          <time dateTime={submittedAt} title={formatDateTime(submittedAt, undefined, locale)}>
            {age}
          </time>
        );
      },
    },
  ];
  const table = useTable({
    data: projects,
    columns,
    features: collectionTableFeatures,
    getRowId: (project) => project.projectId,
    manualPagination: true,
    enableSorting: false,
  });

  return (
    <CollectionResults
      table={table}
      label={t(($) => $.projectsNeedingAttention)}
      identityColumn="projectName"
      recordLabel={(project) => project.projectName}
      compact
    />
  );
}
