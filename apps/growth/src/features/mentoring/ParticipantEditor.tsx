import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { UserPlusIcon, UserMinusIcon, XIcon, RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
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
  AlertDialogAction,
  AlertDialogCancel,
} from '@umbrine/ui/components/alert-dialog';
import { mentoringApi, type Participant, type ParticipantKind, type ParticipantSet } from './api';
import { ParticipantList } from './ParticipantList';
import { AssignmentHistory } from './AssignmentHistory';
import { RoadmapAssessors } from './RoadmapAssessors';

export function ParticipantEditor({
  organizationSlug,
  personSlug,
  userId,
  onClose,
}: {
  organizationSlug: string;
  personSlug: string;
  userId: string;
  onClose: () => void;
}) {
  const { t } = useTranslation('mentoring');
  const { t: reviewText } = useTranslation('objectiveReviews');
  const client = useQueryClient();
  const queryKey = ['growth-participants', userId, organizationSlug, personSlug];
  const query = useQuery({
    queryKey,
    queryFn: () => mentoringApi.participants(organizationSlug, personSlug),
    meta: { errorDisplay: 'inline' },
  });
  const [removing, setRemoving] = useState<{
    participant: Participant;
    version: ParticipantSet['version'];
  } | null>(null);
  const refresh = useRefreshPhase();
  const change = useMutation({
    mutationFn: (request: Parameters<typeof mentoringApi.change>[2]) =>
      mentoringApi.change(organizationSlug, personSlug, request),
    onMutate: refresh.newRun,
    onSuccess: async (result, _variables, run) => {
      client.setQueryData(queryKey, result);
      setRemoving(null);
      refresh.enter(run);

      await Promise.all([
        client.invalidateQueries({ queryKey: ['growth-mentoring', userId, organizationSlug] }),
        client.invalidateQueries({
          queryKey: ['growth-assignment-history', userId, organizationSlug, personSlug],
        }),
        client.invalidateQueries({
          queryKey: ['growth-my-participants', userId, organizationSlug],
        }),
        client.invalidateQueries({ queryKey: ['growth-shared', userId, organizationSlug] }),
      ]);
    },
    meta: { errorDisplay: 'inline' },
  });
  const refreshing = refresh.isActive(change);
  useUnsavedChanges(change.isPending && !refreshing);
  return (
    <RecordPanel
      title={query.data?.displayName ?? t(($) => $.participants)}
      description={t(($) => $.permissionHelp)}
      onClose={onClose}
      busy={change.isPending}
    >
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(set) => (
          <>
            <ErrorMessage error={change.error} />
            {change.error && (
              <Button
                variant="outline"
                disabled={change.isPending}
                onClick={() => void query.refetch().then(() => change.reset())}
              >
                <RefreshCwIcon aria-hidden="true" />
                {t(($) => $.refresh)}
              </Button>
            )}
            <RecordTabs
              label={t(($) => $.participants)}
              keepMounted
              items={[
                {
                  value: 'participants',
                  label: t(($) => $.participants),
                  count: set.participants.length,
                  content: (
                    <div className="space-y-6">
                      <ParticipantList
                        participants={set.participants}
                        busy={change.isPending}
                        onRemove={(participant) => {
                          change.reset();
                          setRemoving({ participant, version: set.version });
                        }}
                      />
                      {set.participants.some((person) => !person.isAvailable) && (
                        <p>{t(($) => $.unavailableHelp)}</p>
                      )}
                      <AddParticipant
                        organizationSlug={organizationSlug}
                        personSlug={personSlug}
                        userId={userId}
                        participants={set.participants}
                        busy={change.isPending}
                        added={refreshing && !!change.variables?.isAssigned}
                        onAdd={async (person, kind) => {
                          await change.mutateAsync({
                            userId: person,
                            kind,
                            isAssigned: true,
                            expectedVersion: set.version,
                          });
                        }}
                      />
                    </div>
                  ),
                },
                {
                  value: 'approvers',
                  label: reviewText(($) => $.assignment),
                  content: (
                    <RoadmapAssessors
                      organizationSlug={organizationSlug}
                      personSlug={personSlug}
                      userId={userId}
                    />
                  ),
                },
                {
                  value: 'history',
                  label: t(($) => $.history),
                  content: (
                    <AssignmentHistory
                      organizationSlug={organizationSlug}
                      personSlug={personSlug}
                      userId={userId}
                    />
                  ),
                },
              ]}
            />
            {removing && (
              <AlertDialog
                open
                onOpenChange={(open) => {
                  if (!open && !change.isPending) setRemoving(null);
                }}
              >
                <AlertDialogContent>
                  <AlertDialogHeader>
                    <AlertDialogTitle>{t(($) => $.removeTitle)}</AlertDialogTitle>
                    <AlertDialogDescription>
                      {t(($) => $.removeHelp, { name: removing.participant.displayName })}
                    </AlertDialogDescription>
                  </AlertDialogHeader>
                  <ErrorMessage error={change.error} />
                  <AlertDialogFooter>
                    <AlertDialogCancel disabled={change.isPending}>
                      <XIcon aria-hidden="true" />
                      {t(($) => $.cancel)}
                    </AlertDialogCancel>
                    <AlertDialogAction
                      variant="destructive"
                      disabled={change.isPending}
                      onClick={(event) => {
                        event.preventDefault();
                        change.mutate({
                          userId: removing.participant.userId,
                          kind: removing.participant.kind,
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
            )}
          </>
        )}
      </QueryContent>
    </RecordPanel>
  );
}

function AddParticipant({
  organizationSlug,
  personSlug,
  userId,
  participants,
  busy,
  added,
  onAdd,
}: {
  organizationSlug: string;
  personSlug: string;
  userId: string;
  participants: Participant[];
  busy: boolean;
  /** The chosen participant is recorded; only related data is still refreshing. */
  added: boolean;
  onAdd: (userId: string, kind: ParticipantKind) => Promise<void>;
}) {
  const { t } = useTranslation('mentoring');
  const form = useForm({
    defaultValues: { userId: '', kind: 'mentor' as ParticipantKind },
    onSubmit: async ({ value }) => {
      if (!value.userId || busy) return;
      try {
        await onAdd(value.userId, value.kind);
        form.reset();
      } catch {
        /* The mutation renders the operation error. */
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  useUnsavedChanges(!added && (!!values.userId || values.kind !== 'mentor'));
  const [input, setInput] = useState('');
  const search = useDebouncedValue(input, 200);
  const options = useInfiniteQuery({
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
  const duplicate = participants.some(
    (person) => person.userId === values.userId && person.kind === values.kind,
  );
  return (
    <form
      className="space-y-4 rounded-xl border border-border p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void form.handleSubmit();
      }}
    >
      <h3>{t(($) => $.addParticipant)}</h3>
      <FieldSelect
        label={t(($) => $.choosePerson)}
        value={values.userId}
        disabled={busy}
        options={[
          { value: '', label: t(($) => $.choosePerson) },
          ...(input === search
            ? (options.data?.pages.flatMap((page) => page.items) ?? [])
            : []
          ).map((person) => ({ value: person.userId, label: person.displayName })),
        ]}
        onChange={(value) => form.setFieldValue('userId', value)}
        onSearch={setInput}
        loading={options.isFetching || input !== search}
        error={options.error}
        onRetry={() => void options.refetch()}
        hasMore={options.hasNextPage}
        onLoadMore={() => void options.fetchNextPage()}
      />
      <FieldSelect
        label={t(($) => $.chooseKind)}
        value={values.kind}
        disabled={busy}
        options={(['mentor', 'reader'] as const).map((kind) => ({
          value: kind,
          label: t(($) => $[kind]),
        }))}
        onChange={(value) => {
          if (value === 'mentor' || value === 'reader') form.setFieldValue('kind', value);
        }}
      />
      <Button type="submit" disabled={!values.userId || duplicate || busy}>
        <UserPlusIcon aria-hidden="true" />
        {t(($) => $.add)}
      </Button>
    </form>
  );
}
