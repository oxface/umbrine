import { useTable, type ColumnDef } from '@tanstack/react-table';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { formatWorkDate } from './reporting-dates';
import type { OvertimeRequest } from './api';

const statuses = {
  Pending: { label: 'overtimePending', variant: 'secondary' },
  Approved: { label: 'overtimeAuthorized', variant: 'outline' },
  Refused: { label: 'overtimeRefused', variant: 'destructive' },
} as const;

/** Only a live pending request awaits a decision; a voided one stays as history. */
export function isOvertimeDecidable(request: OvertimeRequest) {
  return request.status === 'Pending' && !request.voidedAt;
}

export function overtimeRequestKind(request: OvertimeRequest) {
  if (!request.entryId) return 'plannedOvertime';
  return request.advanceRequestId ? 'actualOvertimeFromAdvance' : 'actualOvertime';
}

export function OvertimeRequestStatus({ request }: { request: OvertimeRequest }) {
  const { t } = useTranslation('timeReporting');
  if (!request.status) return null;

  const { label, variant } = statuses[request.status];
  return (
    <div className="grid min-w-0 justify-items-start gap-1">
      {request.voidedAt ? (
        <>
          <Badge variant="outline">{t(($) => $.overtimeVoided)}</Badge>
          <p className="m-0 text-xs wrap-break-word text-muted-foreground">
            {t(($) => $.overtimeVoidedHelp, { status: t(($) => $[label]) })}
          </p>
        </>
      ) : (
        <Badge variant={variant}>{t(($) => $[label])}</Badge>
      )}
      {isOvertimeDecidable(request) && request.awaitsApproverReassignment && (
        <p className="m-0 text-xs wrap-break-word text-muted-foreground">
          {t(($) => $.overtimeAwaitingReassignment)}
        </p>
      )}
      {request.decisionReason && (
        <p className="m-0 text-xs wrap-break-word whitespace-pre-wrap text-muted-foreground">
          {request.decisionReason}
        </p>
      )}
    </div>
  );
}

export function OvertimeRequestTable({
  requests,
  onOpen,
}: {
  requests: OvertimeRequest[];
  onOpen?: (request: OvertimeRequest) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const columns: ColumnDef<typeof collectionTableFeatures, OvertimeRequest>[] = [
    ...(onOpen ? [{ accessorKey: 'personName', header: t(($) => $.person) }] : []),
    {
      accessorKey: 'workDate',
      header: t(($) => $.workDate),
      cell: ({ row }) => (
        <time dateTime={row.original.workDate}>
          {formatWorkDate(locale, row.original.workDate)}
        </time>
      ),
    },
    { accessorKey: 'projectName', header: t(($) => $.project) },
    {
      id: 'requestKind',
      header: t(($) => $.overtimeRequestKind),
      cell: ({ row }) => t(($) => $[overtimeRequestKind(row.original)]),
    },
    {
      accessorKey: 'articleName',
      header: t(($) => $.article),
      cell: ({ row }) => row.original.articleName ?? '—',
    },
    {
      accessorKey: 'hours',
      header: t(($) => $.overtimeHours),
      cell: ({ row }) => (
        <span className="tabular-nums">
          {t(($) => $.hoursAmount, { hours: formatNumber(Number(row.original.hours), locale) })}
        </span>
      ),
    },
    {
      id: 'status',
      header: t(($) => $.status),
      cell: ({ row }) => <OvertimeRequestStatus request={row.original} />,
    },
  ];
  const table = useTable({
    data: requests,
    columns,
    features: collectionTableFeatures,
    getRowId: (row) => row.id,
    manualPagination: true,
    enableSorting: false,
  });

  return (
    <CollectionResults
      table={table}
      compact
      label={t(($) => $.overtimeRequests)}
      identityColumn="projectName"
      recordLabel={(request) => request.projectName}
      onOpenRecord={onOpen}
    />
  );
}
