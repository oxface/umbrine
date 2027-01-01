import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { UserPlusIcon, UserMinusIcon, RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogCancel,
  AlertDialogAction,
} from '@umbrine/ui/components/alert-dialog';
import { assessorsApi, type AssessorSet } from './assessors-api';
import { mentoringApi } from './api';
import { AssessorList } from './AssessorList';
import { AssignmentHistory } from './AssignmentHistory';

export function AssessorEditor({
  organizationSlug,
  personSlug,
  userId,
  roadmapId,
}: {
  organizationSlug: string;
  personSlug: string;
  userId: string;
  roadmapId: string;
}) {
  const { t } = useTranslation('objectiveReviews');
  const { t: common } = useTranslation('common');
  const client = useQueryClient();
  const queryKey = ['growth-assessors', userId, organizationSlug, personSlug, roadmapId];
  const query = useQuery({
    queryKey,
    queryFn: () => assessorsApi.get(organizationSlug, personSlug, roadmapId),
    meta: { errorDisplay: 'inline' },
  });
  const [removing, setRemoving] = useState<{
    assessor: AssessorSet['assessors'][number];
    version: AssessorSet['version'];
  } | null>(null);
  const form = useForm({
    defaultValues: { userId: '' },
    onSubmit: async ({ value }) => {
      if (!value.userId || !query.data) return;
      try {
        await change.mutateAsync({
          userId: value.userId,
          isAssigned: true,
          expectedVersion: query.data.version,
        });
        form.reset();
      } catch {
        /* Preserve the selection on an assignment conflict. */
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
    enabled: query.data?.state === 'active',
    meta: { errorDisplay: 'inline' },
  });
  const refresh = useRefreshPhase();
  const change = useMutation({
    mutationFn: (body: Parameters<typeof assessorsApi.change>[3]) =>
      assessorsApi.change(organizationSlug, personSlug, roadmapId, body),
    onMutate: refresh.newRun,
    onSuccess: async (result, _variables, run) => {
      client.setQueryData(queryKey, result);
      setRemoving(null);
      refresh.enter(run);

      await Promise.all([
        client.invalidateQueries({
          queryKey: ['growth-assessor-roadmaps', userId, organizationSlug, personSlug],
        }),
        client.invalidateQueries({
          queryKey: ['growth-assessor-history', userId, organizationSlug, personSlug, roadmapId],
        }),
        client.invalidateQueries({
          queryKey: ['growth-own-assessors', userId, organizationSlug, roadmapId],
        }),
        client.invalidateQueries({ queryKey: ['growth-own-review', userId, organizationSlug] }),
        client.invalidateQueries({ queryKey: ['growth-review', userId, organizationSlug] }),
        client.invalidateQueries({
          queryKey: ['growth-shared', userId, organizationSlug, personSlug],
        }),
      ]);
    },
    meta: { errorDisplay: 'inline' },
  });
  const refreshing = refresh.isActive(change);
  // A removal keeps a person chosen for the next assignment; an accepted assignment has used them up.
  const assigned = refreshing && change.variables?.isAssigned;
  useUnsavedChanges((!!chosen && !assigned) || (change.isPending && !refreshing));
  return (
    <QueryContent state={query} loading={t(($) => $.loading)}>
      {(set) => (
        <section className="space-y-5 rounded-lg border border-border p-4">
          <h3>{t(($) => $.assessors)}</h3>
          <AssessorList
            assessors={set.assessors}
            busy={change.isPending}
            onRemove={
              set.state === 'active'
                ? (assessor) => setRemoving({ assessor, version: set.version })
                : undefined
            }
          />
          <ErrorMessage error={change.error} />
          {change.error && (
            <Button
              variant="outline"
              onClick={() => void query.refetch().then(() => change.reset())}
              disabled={change.isPending}
            >
              <RefreshCwIcon aria-hidden="true" />
              {t(($) => $.refresh)}
            </Button>
          )}
          {set.state === 'active' && (
            <>
              <form
                className="space-y-4"
                onSubmit={(event) => {
                  event.preventDefault();
                  void form.handleSubmit();
                }}
              >
                <FieldSelect
                  label={t(($) => $.chooseAssessor)}
                  value={chosen}
                  disabled={change.isPending}
                  options={[
                    { value: '', label: t(($) => $.chooseAssessor) },
                    ...(input === search
                      ? (candidates.data?.pages.flatMap((page) => page.items) ?? [])
                      : []
                    )
                      .filter(
                        (person) =>
                          !set.assessors.some((item) => item.actor.userId === person.userId),
                      )
                      .map((person) => ({ value: person.userId, label: person.displayName })),
                  ]}
                  onChange={(value) => form.setFieldValue('userId', value)}
                  onSearch={setInput}
                  loading={candidates.isFetching || input !== search}
                  error={candidates.error}
                  onRetry={() => void candidates.refetch()}
                  hasMore={candidates.hasNextPage}
                  onLoadMore={() => void candidates.fetchNextPage()}
                />
                <p className="text-sm text-muted-foreground">{t(($) => $.eligibleHelp)}</p>
                <Button
                  type="submit"
                  disabled={
                    !chosen ||
                    change.isPending ||
                    set.assessors.some((item) => item.actor.userId === chosen)
                  }
                >
                  <UserPlusIcon aria-hidden="true" />
                  {t(($) => $.assign)}
                </Button>
              </form>
            </>
          )}
          <details className="space-y-3">
            <summary className="cursor-pointer font-medium">{t(($) => $.assessorHistory)}</summary>
            <AssignmentHistory
              organizationSlug={organizationSlug}
              personSlug={personSlug}
              userId={userId}
              roadmapId={roadmapId}
            />
          </details>
          <AlertDialog
            open={!!removing}
            onOpenChange={(open) => {
              if (!open) setRemoving(null);
            }}
          >
            <AlertDialogContent>
              <AlertDialogHeader>
                <AlertDialogTitle>{t(($) => $.remove)}</AlertDialogTitle>
                <AlertDialogDescription>
                  {t(($) => $.removeAssessorHelp, { name: removing?.assessor.actor.displayName })}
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
                    if (removing)
                      change.mutate({
                        userId: removing.assessor.actor.userId,
                        isAssigned: false,
                        expectedVersion: removing.version,
                      });
                  }}
                >
                  <UserMinusIcon aria-hidden="true" />
                  {t(($) => $.remove)}
                </AlertDialogAction>
              </AlertDialogFooter>
            </AlertDialogContent>
          </AlertDialog>
        </section>
      )}
    </QueryContent>
  );
}
