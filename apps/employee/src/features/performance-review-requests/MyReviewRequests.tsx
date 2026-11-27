import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { PlusIcon } from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { ContextHelp } from '@umbrine/app-shell/help';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { reviewRequestsApi, type ReviewRequest } from './api';
import { RequestReviewPanel } from './RequestReviewPanel';

export function MyReviewRequests({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('performanceReviews');
  const locale = useLocale();
  const { user } = useAccount();
  const cache = useQueryClient();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const [composing, setComposing] = useState(false);
  const [selectedId, setSelectedId] = useState<string>();
  const [notice, setNotice] = useState<'requestSent' | 'requestWithdrawn'>();
  const key = ['employee-performance-review-requests', user.id, organizationSlug];
  const query = useQuery({
    queryKey: [...key, page],
    queryFn: () => reviewRequestsApi.list(organizationSlug, page),
    meta: { errorDisplay: 'inline' },
  });
  const items = query.data?.requests.items ?? [];
  const selected = items.find((item) => item.id === selectedId);
  const recordLabel = (row: ReviewRequest) => formatDateTime(row.requestedAt, undefined, locale);
  const columns: ColumnDef<typeof collectionTableFeatures, ReviewRequest>[] = [
    { id: 'requestedAt', accessorKey: 'requestedAt', header: t(($) => $.requestedAt) },
    {
      id: 'status',
      header: t(($) => $.requestStatus),
      cell: ({ row }) => <Badge variant="secondary">{t(($) => $[row.original.status])}</Badge>,
    },
    {
      id: 'note',
      header: t(($) => $.requestNote),
      cell: ({ row }) => <span className="line-clamp-2">{row.original.note || '—'}</span>,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: items,
    getRowId: (row) => row.id,
    manualPagination: true,
    enableSorting: false,
    rowCount: Number(query.data?.requests.totalCount ?? 0),
    state: { pagination: page },
  });
  const withdraw = useMutation({
    mutationFn: (id: string) => reviewRequestsApi.withdraw(organizationSlug, id),
    onSuccess: async () => {
      await cache.invalidateQueries({ queryKey: key });
      setSelectedId(undefined);
      setNotice('requestWithdrawn');
    },
    meta: { errorDisplay: 'inline' },
  });

  return (
    <PageLayout>
      <div className="flex items-center gap-2">
        <h1 className="m-0">{t(($) => $.title)}</h1>
        <ContextHelp article="growth/performance-reviews" label={t(($) => $.title)} />
      </div>
      <QueryContent state={query} loading={t(($) => $.requestsLoading)}>
        {(workspace) => (
          <div className="grid gap-4">
            <CollectionToolbar>
              <Button
                disabled={!workspace.hasAvailableProfile || workspace.hasPendingRequest}
                onClick={() => {
                  setNotice(undefined);
                  setComposing(true);
                }}
              >
                <PlusIcon aria-hidden="true" />
                {t(($) => $.requestReview)}
              </Button>
            </CollectionToolbar>
            {!workspace.hasAvailableProfile && (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $.linkedProfileRequired)}
              </p>
            )}
            {workspace.hasAvailableProfile && workspace.hasPendingRequest && (
              <p className="m-0 text-sm text-muted-foreground">{t(($) => $.oneOpenRequest)}</p>
            )}
            {notice && <SaveStatus state="saved" label={t(($) => $[notice])} />}
            {items.length > 0 ? (
              <div className="overflow-hidden rounded-lg border border-border">
                <CollectionResults
                  table={table}
                  label={t(($) => $.myRequests)}
                  identityColumn="requestedAt"
                  recordLabel={recordLabel}
                  onOpenRecord={(record) => {
                    withdraw.reset();
                    setSelectedId(record.id);
                  }}
                  selectedRecordId={selectedId}
                  columnWidths={{ requestedAt: '30%', status: '20%', note: '50%' }}
                />
                <CollectionPagination
                  total={Number(workspace.requests.totalCount)}
                  {...page}
                  onPageChange={(pageIndex) => setPage({ ...page, pageIndex })}
                  onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
                />
              </div>
            ) : (
              <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noOwnRequests)}</p>
            )}
          </div>
        )}
      </QueryContent>
      {composing && (
        <RequestReviewPanel
          organizationSlug={organizationSlug}
          onClose={() => setComposing(false)}
          onSent={async () => {
            setPage({ ...page, pageIndex: 0 });
            await cache.invalidateQueries({ queryKey: key });
            setComposing(false);
            setNotice('requestSent');
          }}
        />
      )}
      {selected && (
        <RecordPanel
          title={t(($) => $.requestDetails)}
          description={recordLabel(selected)}
          onClose={() => setSelectedId(undefined)}
          busy={withdraw.isPending}
        >
          <Badge variant="secondary">{t(($) => $[selected.status])}</Badge>
          <div>
            <h2 className="m-0 text-sm font-semibold">{t(($) => $.requestNote)}</h2>
            <p className="mt-1 mb-0 whitespace-pre-wrap wrap-break-word">
              {selected.note || t(($) => $.noRequestNote)}
            </p>
          </div>
          {selected.decisionReason && (
            <div>
              <h2 className="m-0 text-sm font-semibold">{t(($) => $.declineReason)}</h2>
              <p className="mt-1 mb-0 whitespace-pre-wrap wrap-break-word">
                {selected.decisionReason}
              </p>
            </div>
          )}
          <ErrorMessage error={withdraw.error} />
          {selected.status === 'AwaitingHr' && (
            <Button
              variant="outline"
              disabled={withdraw.isPending}
              onClick={() => withdraw.mutate(selected.id)}
            >
              {t(($) => $.withdrawRequest)}
            </Button>
          )}
        </RecordPanel>
      )}
    </PageLayout>
  );
}
