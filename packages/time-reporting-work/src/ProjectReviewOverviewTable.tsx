import { useId } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { PendingSubmissionAge } from './PendingSubmissionAge';
import type {
  AccountProjectReviewRollup,
  ProjectReviewOverviewRow,
} from './project-review-overview-query';

const columnWidths = {
  projectName: '12%',
  reviewers: '20%',
  approvedHours: '9%',
  pending: '15%',
  returnedEntries: '15%',
  oldest: '12%',
  status: '17%',
};

export function ProjectReviewOverviewTable({
  account,
  projects,
  asOf,
  onOpen,
}: {
  account: AccountProjectReviewRollup;
  projects: ProjectReviewOverviewRow[];
  asOf: string;
  onOpen?: (project: ProjectReviewOverviewRow) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const headingId = useId();
  const count = (value: number | string) => formatNumber(Number(value), locale);
  const hours = (value: number | string) => t(($) => $.hoursAmount, { hours: count(value) });
  const columns: ColumnDef<typeof collectionTableFeatures, ProjectReviewOverviewRow>[] = [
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
        const { primaryReviewer, substituteReviewer, missingReviewer } = row.original;
        return missingReviewer ? (
          <Badge
            variant="destructive"
            className="h-auto max-w-full py-0.5 text-start whitespace-normal"
          >
            {t(($) => $.missingReviewer)}
          </Badge>
        ) : (
          <dl className="m-0 grid gap-1 wrap-break-word">
            {primaryReviewer && (
              <div className="flex flex-wrap items-baseline gap-x-2">
                <dt className="text-xs text-muted-foreground">{t(($) => $.primaryReviewer)}</dt>
                <dd className="m-0">{primaryReviewer.name}</dd>
              </div>
            )}
            {substituteReviewer && (
              <div className="flex flex-wrap items-baseline gap-x-2">
                <dt className="text-xs text-muted-foreground">{t(($) => $.substituteReviewer)}</dt>
                <dd className="m-0">{substituteReviewer.name}</dd>
              </div>
            )}
          </dl>
        );
      },
    },
    {
      accessorKey: 'approvedHours',
      header: t(($) => $.approved),
      cell: ({ row }) => <span className="tabular-nums">{hours(row.original.approvedHours)}</span>,
    },
    {
      id: 'pending',
      header: t(($) => $.awaitingApproval),
      cell: ({ row }) => (
        <div className="tabular-nums">
          {hours(row.original.pendingHours)}
          {Number(row.original.pendingEntries) > 0 && (
            <p className="m-0 text-xs text-muted-foreground">
              {t(($) => $.projectReviewPendingEntries, {
                count: Number(row.original.pendingEntries),
              })}
            </p>
          )}
        </div>
      ),
    },
    {
      accessorKey: 'returnedEntries',
      header: t(($) => $.projectReviewAwaitingResubmission),
      cell: ({ row }) => (
        <span className="tabular-nums">{count(row.original.returnedEntries)}</span>
      ),
    },
    {
      id: 'oldest',
      header: t(($) => $.oldestPendingSubmission),
      cell: ({ row }) => (
        <PendingSubmissionAge asOf={asOf} submittedAt={row.original.oldestSubmittedAt} />
      ),
    },
    {
      id: 'status',
      header: t(($) => $.status),
      cell: ({ row }) => {
        const project = row.original;
        const key = project.noSubmissions
          ? 'projectReviewNoSubmissions'
          : project.reviewed
            ? 'projectReviewReviewed'
            : 'projectReviewNeedsAttention';
        return (
          <Badge
            variant={project.reviewed ? 'secondary' : 'outline'}
            className="h-auto max-w-full py-0.5 text-start whitespace-normal"
          >
            {t(($) => $[key])}
          </Badge>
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
    <section aria-labelledby={headingId} className="min-w-0">
      <div className="flex flex-wrap items-baseline gap-x-3 gap-y-1 rounded-t-md border border-border bg-muted/60 px-3 py-2">
        <h3 id={headingId} className="m-0 text-sm font-semibold">
          {account.customerAccountName ?? t(($) => $.projectReviewInternal)}
        </h3>
        <p className="m-0 text-xs text-muted-foreground">
          {t(($) => $.projectReviewRollup, {
            reviewed: count(account.reviewedProjects),
            total: count(account.projects),
          })}
          {Number(account.pendingEntries) > 0 &&
            ' · ' +
              t(($) => $.projectReviewPendingEntries, { count: Number(account.pendingEntries) })}
          {Number(account.returnedEntries) > 0 &&
            ' · ' +
              t(($) => $.projectReviewReturnedEntries, { count: Number(account.returnedEntries) })}
        </p>
      </div>
      <CollectionResults
        table={table}
        label={t(($) => $.projectReviewOverview)}
        identityColumn="projectName"
        recordLabel={(project) => project.projectName}
        onOpenRecord={onOpen}
        columnWidths={columnWidths}
        compact
      />
    </section>
  );
}
