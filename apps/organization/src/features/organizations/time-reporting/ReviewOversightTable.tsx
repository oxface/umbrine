import { useTable, type ColumnDef } from '@tanstack/react-table';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { PendingSubmissionAge } from '@umbrine/time-reporting-work';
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
        const { missingReviewer, primaryReviewer, substituteReviewer, awaitsReviewerDesignation } =
          row.original;
        if (missingReviewer)
          return <Badge variant="destructive">{t(($) => $.missingReviewer)}</Badge>;

        return (
          <div className="grid gap-1">
            <dl className="m-0 grid gap-1 wrap-break-word">
              {primaryReviewer && (
                <div className="flex flex-wrap items-baseline gap-x-2">
                  <dt className="text-xs text-muted-foreground">{t(($) => $.primaryReviewer)}</dt>
                  <dd className="m-0">{primaryReviewer}</dd>
                </div>
              )}
              {substituteReviewer && (
                <div className="flex flex-wrap items-baseline gap-x-2">
                  <dt className="text-xs text-muted-foreground">
                    {t(($) => $.substituteReviewer)}
                  </dt>
                  <dd className="m-0">{substituteReviewer}</dd>
                </div>
              )}
            </dl>
            {awaitsReviewerDesignation && (
              <Badge variant="destructive" className="justify-self-start">
                {t(($) => $.awaitingReviewerDesignation)}
              </Badge>
            )}
          </div>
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
      cell: ({ row }) => (
        <PendingSubmissionAge asOf={asOf} submittedAt={row.original.oldestSubmittedAt} />
      ),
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
