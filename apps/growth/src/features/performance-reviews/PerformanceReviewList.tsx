import { useState } from 'react';
import { Link, useNavigate } from '@tanstack/react-router';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useForm, useSelector } from '@tanstack/react-form';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { PlusIcon, RefreshCwIcon } from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { performanceApi, type ReviewSummary } from './api';

export function PerformanceReviewList({
  organizationSlug,
  canPrepare,
}: {
  organizationSlug: string;
  canPrepare: boolean;
}) {
  const { t } = useTranslation('performanceReviews');
  const { t: tCommon } = useTranslation('common');
  const { user } = useAccount();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const [creating, setCreating] = useState(false);
  const query = useQuery({
    queryKey: ['growth-performance-reviews', user.id, organizationSlug, page],
    queryFn: () => performanceApi.list(organizationSlug, page.pageIndex, page.pageSize),
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, ReviewSummary>[] = [
    { id: 'title', accessorKey: 'title', header: t(($) => $.name), enableSorting: false },
    {
      id: 'person',
      accessorFn: (row) => row.person.name,
      header: t(($) => $.person),
      enableSorting: false,
    },
    {
      id: 'state',
      header: t(($) => $.progress),
      enableSorting: false,
      cell: ({ row }) => (
        <div className="flex flex-wrap gap-2">
          <Badge variant="secondary">{t(($) => $[row.original.state])}</Badge>
          {row.original.activeStage && row.original.state === 'Assessing' && (
            <span className="text-sm">
              {row.original.activeStage} · {row.original.pendingParticipants} {t(($) => $.pending)}
            </span>
          )}
        </div>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data?.items ?? [],
    getRowId: (row) => row.id,
    manualPagination: true,
    manualSorting: true,
    rowCount: Number(query.data?.totalCount ?? 0),
    state: { pagination: page },
  });
  return (
    <div className="space-y-6">
      <CollectionToolbar>
        {canPrepare && (
          <Button onClick={() => setCreating(true)}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $.newReview)}
          </Button>
        )}
        <Button variant="outline" onClick={() => void query.refetch()}>
          <RefreshCwIcon aria-hidden="true" />
          {t(($) => $.refresh)}
        </Button>
      </CollectionToolbar>
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(data) =>
          data.items.length ? (
            <div className="overflow-hidden rounded-lg border border-border">
              <CollectionResults
                table={table}
                label={t(($) => $.title)}
                identityColumn="title"
                recordLabel={(row) => row.title}
                recordLink={(row) => (
                  <Link
                    to="/organizations/$organizationSlug/performance-reviews/$reviewId"
                    params={{ organizationSlug, reviewId: row.id }}
                  />
                )}
              />
              <CollectionPagination
                total={Number(data.totalCount)}
                {...page}
                onPageChange={(pageIndex) => setPage({ ...page, pageIndex })}
                onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
              />
            </div>
          ) : page.pageIndex > 0 && Number(data.totalCount) > 0 ? (
            <div className="grid justify-items-start gap-3">
              <p role="status" className="m-0 text-muted-foreground">
                {tCommon(($) => $['collection-pagination.emptyPage'])}
              </p>
              <Button
                variant="outline"
                onClick={() => setPage((current) => ({ ...current, pageIndex: 0 }))}
              >
                {tCommon(($) => $['collection-pagination.firstPage'])}
              </Button>
            </div>
          ) : (
            <p>{t(($) => $.empty)}</p>
          )
        }
      </QueryContent>
      {creating && (
        <NewReview organizationSlug={organizationSlug} onClose={() => setCreating(false)} />
      )}
    </div>
  );
}
function NewReview({
  organizationSlug,
  onClose,
}: {
  organizationSlug: string;
  onClose: () => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const { user } = useAccount();
  const navigate = useNavigate();
  const query = useQuery({
    queryKey: ['growth-performance-subjects', user.id, organizationSlug],
    queryFn: () => performanceApi.subjects(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({ defaultValues: { personSlug: '' } });
  const personSlug = useSelector(form.store, (state) => state.values.personSlug);
  const create = useMutation({
    mutationFn: () => performanceApi.create(organizationSlug, personSlug),
    onSuccess: (result) =>
      navigate({
        to: '/organizations/$organizationSlug/performance-reviews/$reviewId',
        params: { organizationSlug, reviewId: result.id },
      }),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <RecordPanel title={t(($) => $.newReview)} onClose={onClose} busy={create.isPending}>
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(subjects) => (
          <div className="space-y-4">
            <FieldSelect
              label={t(($) => $.person)}
              value={personSlug}
              options={[
                { value: '', label: t(($) => $.choose) },
                ...subjects.map((person) => ({ value: person.personSlug, label: person.name })),
              ]}
              onChange={(value) => form.setFieldValue('personSlug', value)}
            />
            <ErrorMessage error={create.error} />
            <Button disabled={!personSlug || create.isPending} onClick={() => create.mutate()}>
              <PlusIcon aria-hidden="true" />
              {t(($) => $.create)}
            </Button>
          </div>
        )}
      </QueryContent>
    </RecordPanel>
  );
}
