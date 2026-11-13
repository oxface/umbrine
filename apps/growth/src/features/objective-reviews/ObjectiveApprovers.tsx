import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { UserCheckIcon, UserMinusIcon, RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogAction,
  AlertDialogCancel,
} from '@umbrine/ui/components/alert-dialog';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { mentoringApi } from '../mentoring/api';
import { AssignmentHistory } from '../mentoring/AssignmentHistory';
import { reviewApi, type Coordination } from './api';

export function ObjectiveApprovers({
  organizationSlug,
  personSlug,
  userId,
}: {
  organizationSlug: string;
  personSlug: string;
  userId: string;
}) {
  const { t } = useTranslation('objectiveReviews');
  const [page, setPage] = useState(0);
  const [size, setSize] = useState(25);
  const [selected, setSelected] = useState<string | null>(null);
  const query = useQuery({
    queryKey: ['growth-approvers', userId, organizationSlug, personSlug, page, size],
    queryFn: () => reviewApi.assignments(organizationSlug, personSlug, page, size),
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, Coordination>[] = [
    {
      id: 'objective',
      header: t(($) => $.reference),
      accessorKey: 'objectiveSlug',
      enableSorting: false,
    },
    {
      id: 'approver',
      header: t(($) => $.approver),
      accessorFn: (row) => row.approver?.actor.displayName ?? t(($) => $.unassigned),
      enableSorting: false,
    },
    {
      id: 'status',
      header: t(($) => $.status),
      accessorFn: (row) => t(($) => $[row.status]),
      enableSorting: false,
    },
    {
      id: 'actions',
      header: t(($) => $.approver),
      enableSorting: false,
      cell: ({ row }) => (
        <Button size="sm" variant="outline" onClick={() => setSelected(row.original.objectiveSlug)}>
          <UserCheckIcon aria-hidden="true" />
          {t(($) => $.assign)}
        </Button>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data?.items ?? [],
    manualSorting: true,
    manualPagination: true,
    getRowId: (row) => row.objectiveSlug,
    rowCount: Number(query.data?.totalCount ?? 0),
    state: { pagination: { pageIndex: page, pageSize: size } },
  });
  const selection = !query.error
    ? query.data?.items.find((item) => item.objectiveSlug === selected)
    : undefined;
  return (
    <div className="space-y-5">
      <p className="text-sm">{t(($) => $.assignmentHelp)}</p>
      <Button variant="outline" disabled={query.isFetching} onClick={() => void query.refetch()}>
        <RefreshCwIcon aria-hidden="true" />
        {t(($) => $.refresh)}
      </Button>
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(data) => (
          <div className="overflow-hidden rounded-xl border border-border bg-card">
            {data.items.length ? (
              <CollectionResults
                table={table}
                label={t(($) => $.assignment)}
                identityColumn="objective"
                recordLabel={(row) => row.objectiveSlug}
                onOpenRecord={(row) => setSelected(row.objectiveSlug)}
                selectedRecordId={selected ?? undefined}
              />
            ) : (
              <p className="p-4">{t(($) => $.empty)}</p>
            )}
            <CollectionPagination
              total={Number(data.totalCount)}
              pageIndex={page}
              pageSize={size}
              onPageChange={setPage}
              onPageSizeChange={(value) => {
                setSize(value);
                setPage(0);
              }}
            />
          </div>
        )}
      </QueryContent>
      {selection && (
        <ApproverForm
          key={selection.objectiveSlug}
          organizationSlug={organizationSlug}
          personSlug={personSlug}
          userId={userId}
          assignment={selection}
        />
      )}
    </div>
  );
}

function ApproverForm({
  organizationSlug,
  personSlug,
  userId,
  assignment,
}: {
  organizationSlug: string;
  personSlug: string;
  userId: string;
  assignment: Coordination;
}) {
  const { t } = useTranslation('objectiveReviews');
  const { t: common } = useTranslation('common');
  const [removing, setRemoving] = useState(false);
  const client = useQueryClient();
  const form = useForm({
    defaultValues: { userId: '' },
    onSubmit: async ({ value }) => {
      if (!value.userId) return;
      try {
        await change.mutateAsync(value.userId);
        form.reset();
      } catch {
        /* Preserve the selection on conflicts. */
      }
    },
  });
  const chosen = useSelector(form.store, (state) => state.values.userId);
  const [input, setInput] = useState('');
  const search = useDebouncedValue(input, 200);
  const candidates = useInfiniteQuery({
    queryKey: ['growth-participant-options', userId, organizationSlug, personSlug, search],
    initialPageParam: 0,
    queryFn: ({ pageParam }) =>
      mentoringApi.candidates(organizationSlug, personSlug, search, pageParam),
    getNextPageParam: (page) =>
      (Number(page.pageIndex) + 1) * Number(page.pageSize) < Number(page.totalCount)
        ? Number(page.pageIndex) + 1
        : undefined,
    meta: { errorDisplay: 'inline' },
  });
  const change = useMutation({
    mutationFn: (recipient: string | null) =>
      reviewApi.assign(organizationSlug, personSlug, assignment.objectiveSlug, {
        userId: recipient,
        expectedAssignmentVersion: assignment.assignmentVersion,
      }),
    onSuccess: async () => {
      setRemoving(false);
      await Promise.all([
        client.invalidateQueries({
          queryKey: ['growth-approvers', userId, organizationSlug, personSlug],
        }),
        client.invalidateQueries({
          queryKey: ['growth-own-review', userId, organizationSlug, assignment.objectiveSlug],
        }),
        client.invalidateQueries({
          queryKey: ['growth-review', userId, organizationSlug, assignment.objectiveSlug],
        }),
        client.invalidateQueries({
          queryKey: [
            'growth-approver-history',
            userId,
            organizationSlug,
            personSlug,
            assignment.objectiveSlug,
          ],
        }),
      ]);
    },
    meta: { errorDisplay: 'inline' },
  });
  useUnsavedChanges(!!chosen || change.isPending);
  return (
    <form
      className="space-y-4 rounded-lg border border-border p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void form.handleSubmit();
      }}
    >
      <h3 className="break-all">{assignment.objectiveSlug}</h3>
      <p>{assignment.approver?.actor.displayName ?? t(($) => $.unassigned)}</p>
      {assignment.approver && !assignment.approver.isReady && (
        <p className="text-sm text-destructive">{t(($) => $.notReady)}</p>
      )}
      <ErrorMessage error={change.error} />
      <FieldSelect
        label={t(($) => $.chooseApprover)}
        value={chosen}
        disabled={change.isPending}
        options={[
          { value: '', label: t(($) => $.chooseApprover) },
          ...(input === search
            ? (candidates.data?.pages.flatMap((page) => page.items) ?? [])
            : []
          ).map((person) => ({ value: person.userId, label: person.displayName })),
        ]}
        onChange={(value) => form.setFieldValue('userId', value)}
        onSearch={setInput}
        loading={candidates.isFetching || input !== search}
        error={candidates.error}
        onRetry={() => void candidates.refetch()}
        hasMore={candidates.hasNextPage}
        onLoadMore={() => void candidates.fetchNextPage()}
      />
      <div className="flex flex-wrap gap-2">
        <Button
          type="submit"
          disabled={!chosen || chosen === assignment.approver?.actor.userId || change.isPending}
        >
          <UserCheckIcon aria-hidden="true" />
          {t(($) => $.assign)}
        </Button>
        {assignment.approver && (
          <Button variant="outline" disabled={change.isPending} onClick={() => setRemoving(true)}>
            <UserMinusIcon aria-hidden="true" />
            {t(($) => $.remove)}
          </Button>
        )}
      </div>
      <AlertDialog open={removing} onOpenChange={setRemoving}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t(($) => $.remove)}</AlertDialogTitle>
            <AlertDialogDescription>
              {t(($) => $.removeApproverHelp, {
                name: assignment.approver?.actor.displayName,
                objective: assignment.objectiveSlug,
              })}
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={change.isPending}>
              {common(($) => $['actions.cancel'])}
            </AlertDialogCancel>
            <AlertDialogAction
              disabled={change.isPending}
              onClick={(event) => {
                event.preventDefault();
                change.mutate(null);
              }}
            >
              <UserMinusIcon aria-hidden="true" />
              {t(($) => $.remove)}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
      <details className="space-y-3">
        <summary className="cursor-pointer font-medium">{t(($) => $.approverHistory)}</summary>
        <AssignmentHistory
          organizationSlug={organizationSlug}
          personSlug={personSlug}
          userId={userId}
          objectiveSlug={assignment.objectiveSlug}
        />
      </details>
    </form>
  );
}
