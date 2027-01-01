import { useState } from 'react';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import {
  absenceCategoryLabels,
  formatReportingMonth,
  formatWorkDate,
  timeReportingQueryKey,
} from '@umbrine/time-reporting-work';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@umbrine/ui/components/table';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import {
  absenceReconciliationApi,
  reportingCoverageKey,
  type AbsenceProposal,
  type AbsenceProposalStatus,
} from './api';

const labels = {
  Pending: 'absenceAdjustmentPending',
  Applied: 'absenceAdjustmentApplied',
  Superseded: 'absenceAdjustmentSuperseded',
  Matched: 'absenceAdjustmentMatched',
} as const satisfies Record<AbsenceProposalStatus, string>;

export function AbsenceReconciliationPanel({
  organizationSlug,
  canApprove,
}: {
  organizationSlug: string;
  canApprove: boolean;
}) {
  const { t } = useTranslation('timeReporting');
  const { user } = useAccount();
  const client = useQueryClient();
  const [status, setStatus] = useState<AbsenceProposalStatus>();
  const [page, setPage] = useState({ index: 0, size: 25 });
  const [selected, setSelected] = useState<string>();
  const key = ['absence-reconciliation', user.id, organizationSlug] as const;
  const query = useQuery({
    queryKey: [...key, status, page],
    queryFn: () => absenceReconciliationApi.list(organizationSlug, status, page.index, page.size),
    meta: { errorDisplay: 'inline' },
  });
  const refresh = useRefreshPhase();
  const approve = useMutation({
    mutationFn: (proposal: AbsenceProposal) =>
      absenceReconciliationApi.approve(organizationSlug, proposal),
    meta: { errorDisplay: 'inline' },
    onMutate: refresh.newRun,
    onSuccess: (_result, _proposal, run) => {
      refresh.enter(run);

      return Promise.all([
        client.invalidateQueries({ queryKey: key }),
        client.invalidateQueries({ queryKey: reportingCoverageKey(user.id, organizationSlug) }),
        client.invalidateQueries({ queryKey: timeReportingQueryKey(user.id, organizationSlug) }),
      ]);
    },
    onError: (error) => {
      if (error instanceof ApiError && (error.status === 404 || error.status === 409)) {
        return client.invalidateQueries({ queryKey: key });
      }
    },
  });
  const proposal = query.data?.items.find((item) => item.id === selected);
  useUnsavedChanges(approve.isPending && !refresh.isActive(approve));

  return (
    <Card size="sm">
      <CardContent className="grid min-w-0 gap-3">
        <CollectionToolbar>
          <FieldSelect
            label={t(($) => $.status)}
            labelSize="sm"
            value={status ?? ''}
            options={[
              { value: '', label: t(($) => $.allReviewStatuses) },
              ...Object.entries(labels).map(([value, label]) => ({
                value,
                label: t(($) => $[label]),
              })),
            ]}
            onChange={(value) => {
              setStatus(
                value && Object.hasOwn(labels, value)
                  ? (value as AbsenceProposalStatus)
                  : undefined,
              );
              setSelected(undefined);
              setPage((current) => ({ ...current, index: 0 }));
            }}
          />
        </CollectionToolbar>
        <QueryContent state={query} loading={t(($) => $.absenceAdjustmentsLoading)}>
          {({ items, pageIndex, totalCount }) =>
            items.length ? (
              <>
                <AbsenceProposalTable
                  items={items}
                  onOpen={(item) => {
                    approve.reset();
                    setSelected(item.id);
                  }}
                />
                <CollectionPagination
                  total={Number(totalCount)}
                  pageIndex={Number(pageIndex)}
                  pageSize={page.size}
                  onPageChange={(index) => setPage((current) => ({ ...current, index }))}
                  onPageSizeChange={(size) => setPage({ index: 0, size })}
                />
              </>
            ) : (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $.noAbsenceAdjustments)}
              </p>
            )
          }
        </QueryContent>
        {proposal && (
          <RecordPanel
            title={t(($) => $.absenceAdjustment)}
            busy={approve.isPending}
            onClose={() => setSelected(undefined)}
          >
            <AbsenceProposalDetails proposal={proposal} />
            <ErrorMessage error={approve.error} />
            {canApprove && proposal.status === 'Pending' && (
              <div className="grid gap-2 border-t border-border pt-3">
                <p className="m-0 text-sm text-muted-foreground">
                  {t(($) => $.absenceAdjustmentReviewHelp)}
                </p>
                <Button
                  type="button"
                  className="w-fit"
                  disabled={approve.isPending}
                  onClick={() => approve.mutate(proposal)}
                >
                  {t(($) => $.absenceAdjustmentApprove)}
                </Button>
              </div>
            )}
          </RecordPanel>
        )}
      </CardContent>
    </Card>
  );
}

function AbsenceProposalTable({
  items,
  onOpen,
}: {
  items: AbsenceProposal[];
  onOpen: (item: AbsenceProposal) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const columns: ColumnDef<typeof collectionTableFeatures, AbsenceProposal>[] = [
    { accessorKey: 'personName', header: t(($) => $.person) },
    {
      accessorKey: 'category',
      header: t(($) => $.absenceAdjustmentCategory),
      cell: ({ row }) =>
        t(($) => $[absenceCategoryLabels[row.original.category] ?? 'absenceUnknown']),
    },
    {
      accessorKey: 'originalMonth',
      header: t(($) => $.absenceAdjustmentOriginalMonth),
      cell: ({ row }) => formatReportingMonth(locale, row.original.originalMonth),
    },
    {
      accessorKey: 'reportingMonth',
      header: t(($) => $.absenceAdjustmentPostingMonth),
      cell: ({ row }) => formatReportingMonth(locale, row.original.reportingMonth),
    },
    {
      id: 'netHours',
      header: t(($) => $.absenceAdjustmentNetChange),
      cell: ({ row }) =>
        new Intl.NumberFormat(locale, { signDisplay: 'exceptZero' }).format(
          row.original.changes.reduce(
            (total, change) => total + Math.round(Number(change.hours) * 100),
            0,
          ) / 100,
        ),
    },
    {
      accessorKey: 'status',
      header: t(($) => $.status),
      cell: ({ row }) => (
        <Badge variant={row.original.status === 'Applied' ? 'default' : 'outline'}>
          {t(($) => $[labels[row.original.status]])}
        </Badge>
      ),
    },
  ];
  const table = useTable({
    columns,
    data: items,
    features: collectionTableFeatures,
    manualPagination: true,
    enableSorting: false,
    getRowId: (item) => item.id,
  });
  return (
    <CollectionResults
      table={table}
      label={t(($) => $.absenceAdjustments)}
      identityColumn="personName"
      recordLabel={(item) => item.personName}
      onOpenRecord={onOpen}
      compact
    />
  );
}

function AbsenceProposalDetails({ proposal }: { proposal: AbsenceProposal }) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const details = [
    [t(($) => $.person), proposal.personName],
    [
      t(($) => $.absenceAdjustmentOriginalMonth),
      formatReportingMonth(locale, proposal.originalMonth),
    ],
    [
      t(($) => $.absenceAdjustmentPostingMonth),
      formatReportingMonth(locale, proposal.reportingMonth),
    ],
    [t(($) => $.absenceAdjustmentSourceVersion), String(proposal.sourceVersion)],
    [t(($) => $.status), t(($) => $[labels[proposal.status]])],
    ...(proposal.approvedAt
      ? [[t(($) => $.historyApproved), formatDateTime(proposal.approvedAt, undefined, locale)]]
      : []),
  ];
  const signed = new Intl.NumberFormat(locale, { signDisplay: 'exceptZero' });
  return (
    <div className="grid gap-3">
      <dl className="m-0 grid grid-cols-[auto_minmax(0,1fr)] gap-x-4 gap-y-1.5 text-sm">
        {details.map(([label, value]) => (
          <div className="contents" key={label}>
            <dt className="text-muted-foreground">{label}</dt>
            <dd className="m-0 wrap-break-word">{value}</dd>
          </div>
        ))}
      </dl>
      {proposal.needsMapping && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $.absenceAdjustmentNeedsMapping)}
        </p>
      )}
      {proposal.changes.length ? (
        <Table aria-label={t(($) => $.absenceAdjustmentChanges)}>
          <TableHeader>
            <TableRow>
              <TableHead>{t(($) => $.workDate)}</TableHead>
              <TableHead>{t(($) => $.absenceAdjustmentCategory)}</TableHead>
              <TableHead>{t(($) => $.article)}</TableHead>
              <TableHead className="text-right">{t(($) => $.hours)}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {proposal.changes.map((change, index) => (
              <TableRow key={index}>
                <TableCell>{formatWorkDate(locale, change.workDate)}</TableCell>
                <TableCell className="whitespace-normal">
                  {t(($) => $[absenceCategoryLabels[change.category] ?? 'absenceUnknown'])}
                  {change.category === 3 && (
                    <> · {t(($) => $[change.isPaid ? 'paid' : 'unpaid'])}</>
                  )}
                </TableCell>
                <TableCell className="whitespace-normal">
                  {[change.projectName, change.articleName].filter(Boolean).join(' · ') || '—'}
                </TableCell>
                <TableCell className="text-right tabular-nums">
                  {signed.format(Number(change.hours))}
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      ) : (
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.absenceAdjustmentNoChange)}</p>
      )}
    </div>
  );
}
