import { useState } from 'react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useForm, useSelector } from '@tanstack/react-form';
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { PlusIcon, SaveIcon, CalendarXIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { TextField } from '@umbrine/ui/components/text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
import { usePersonnelPermissions } from '../usePersonnelPermissions';
import { jobProfilesApi, type JobProfileAssignment } from './job-profiles-api';

export function PersonJobProfiles({
  organizationSlug,
  personSlug,
}: {
  organizationSlug: string;
  personSlug: string;
}) {
  const { t } = useTranslation('personnel');
  const { user } = useAccount();
  const permissions = usePersonnelPermissions(organizationSlug);
  const canAssign =
    permissions.query.data?.includes('personnel.people.assign-role-profile') ?? false;
  const query = useQuery({
    queryKey: ['person-job-profiles', user.id, organizationSlug, personSlug],
    queryFn: () => jobProfilesApi.get(organizationSlug, personSlug),
    meta: { errorDisplay: 'inline' },
  });
  const [editing, setEditing] = useState<'new' | JobProfileAssignment | null>(null);
  const columns: ColumnDef<typeof collectionTableFeatures, JobProfileAssignment>[] = [
    {
      id: 'profile',
      header: t(($) => $['roles.profile']),
      accessorFn: (row) => row.profile.name,
      enableSorting: false,
    },
    {
      id: 'job',
      header: t(($) => $['roles.jobTitle']),
      accessorKey: 'jobTitle',
      enableSorting: false,
    },
    {
      id: 'level',
      header: t(($) => $['roles.careerLevel']),
      accessorKey: 'careerLevel',
      enableSorting: false,
    },
    {
      id: 'start',
      header: t(($) => $['roles.startsOn']),
      accessorKey: 'startsOn',
      enableSorting: false,
    },
    {
      id: 'end',
      header: t(($) => $['roles.endsOn']),
      accessorFn: (row) => row.endsOn ?? '—',
      enableSorting: false,
    },
    {
      id: 'actions',
      header: t(($) => $['roles.actions']),
      enableSorting: false,
      cell: ({ row }) =>
        canAssign &&
        !row.original.endsOn && (
          <Button variant="outline" size="sm" onClick={() => setEditing(row.original)}>
            <CalendarXIcon aria-hidden="true" />
            {t(($) => $['roles.end'])}
          </Button>
        ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data?.assignments ?? [],
    getRowId: (row) => row.id,
    manualPagination: true,
    manualSorting: true,
  });
  return (
    <section className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2>{t(($) => $['roles.title'])}</h2>
        {canAssign && (
          <Button onClick={() => setEditing('new')}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $['roles.assign'])}
          </Button>
        )}
      </div>
      <QueryContent state={query} loading={t(($) => $['roles.loading'])}>
        {(data) => (
          <>
            {data.assignments.length ? (
              <div className="overflow-hidden rounded-lg border border-border">
                <CollectionResults
                  table={table}
                  label={t(($) => $['roles.title'])}
                  identityColumn="profile"
                  recordLabel={(row) => row.profile.name}
                />
              </div>
            ) : (
              <p>{t(($) => $['roles.empty'])}</p>
            )}
            {editing && canAssign && (
              <RoleEditor
                key={editing === 'new' ? 'new' : editing.id}
                organizationSlug={organizationSlug}
                personSlug={personSlug}
                version={data.version}
                assignment={editing === 'new' ? undefined : editing}
                onClose={() => setEditing(null)}
              />
            )}
          </>
        )}
      </QueryContent>
    </section>
  );
}

function RoleEditor({
  organizationSlug,
  personSlug,
  version,
  assignment,
  onClose,
}: {
  organizationSlug: string;
  personSlug: string;
  version: number | string;
  assignment?: JobProfileAssignment;
  onClose: () => void;
}) {
  const { t } = useTranslation('personnel');
  const { user } = useAccount();
  const client = useQueryClient();
  const [input, setInput] = useState('');
  const search = useDebouncedValue(input, 200);
  const options = useInfiniteQuery({
    queryKey: ['person-role-options', user.id, organizationSlug, search],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => jobProfilesApi.options(organizationSlug, search, pageParam),
    getNextPageParam: (page) =>
      (Number(page.pageIndex) + 1) * Number(page.pageSize) < Number(page.totalCount)
        ? Number(page.pageIndex) + 1
        : undefined,
    enabled: !assignment,
    meta: { errorDisplay: 'inline' },
  });
  const profiles = options.data?.pages.flatMap((page) => page.items) ?? [];
  const form = useForm({
    defaultValues: {
      profileSlug: '',
      revision: 0,
      jobTitle: '',
      careerLevel: '',
      startsOn: '',
      endsOn: '',
      reason: '',
    },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value);
      } catch {
        /* Keep entered dates and reason after refusal. */
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const refresh = useRefreshPhase();
  const save = useMutation({
    mutationFn: (value: typeof values) =>
      assignment
        ? jobProfilesApi.end(organizationSlug, personSlug, assignment.id, {
            expectedVersion: version,
            endsOn: value.endsOn,
            reason: value.reason,
          })
        : jobProfilesApi.assign(organizationSlug, personSlug, {
            ...value,
            endsOn: value.endsOn || null,
            expectedVersion: version,
          }),
    onMutate: refresh.newRun,
    onSuccess: async (_result, _values, run) => {
      refresh.enter(run);

      await Promise.all([
        client.invalidateQueries({
          queryKey: ['person-job-profiles', user.id, organizationSlug, personSlug],
        }),
        client.invalidateQueries({ queryKey: ['person', user.id, organizationSlug, personSlug] }),
        client.invalidateQueries({
          queryKey: ['person-history', user.id, organizationSlug, personSlug],
        }),
      ]);
      onClose();
    },
    meta: { errorDisplay: 'inline' },
  });
  // The accepted fields stay visible, and disabled, until the refreshes end and the panel closes.
  useUnsavedChanges(
    !refresh.isActive(save) &&
      (save.isPending ||
        Object.entries(values).some(([key, value]) => key !== 'revision' && !!value)),
  );
  const set = form.setFieldValue;
  return (
    <RecordPanel
      title={t(($) => (assignment ? $['roles.end'] : $['roles.assign']))}
      onClose={onClose}
      busy={save.isPending}
    >
      <form
        className="space-y-5"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <fieldset disabled={save.isPending} className="space-y-5 min-w-0">
          {assignment && (
            <p className="font-medium">
              {assignment.profile.name} · {assignment.startsOn}
            </p>
          )}
          {!assignment && (
            <>
              <FieldSelect
                label={t(($) => $['roles.profile'])}
                value={values.profileSlug}
                options={[
                  { value: '', label: t(($) => $['roles.choose']) },
                  ...profiles.map((profile) => ({ value: profile.slug, label: profile.name })),
                ]}
                onSearch={setInput}
                onChange={(slug) => {
                  set('profileSlug', slug);
                  set(
                    'revision',
                    Number(profiles.find((profile) => profile.slug === slug)?.revision ?? 0),
                  );
                }}
                loading={options.isFetching}
                error={options.error}
                onRetry={() => void options.refetch()}
                hasMore={options.hasNextPage}
                onLoadMore={() => void options.fetchNextPage()}
              />
              <TextField
                label={t(($) => $['roles.jobTitle'])}
                value={values.jobTitle}
                onChange={(value) => set('jobTitle', value)}
                maxLength={200}
              />
              <TextField
                label={t(($) => $['roles.careerLevel'])}
                value={values.careerLevel}
                onChange={(value) => set('careerLevel', value)}
                maxLength={100}
              />
              <TextField
                label={t(($) => $['roles.startsOn'])}
                type="date"
                value={values.startsOn}
                onChange={(value) => set('startsOn', value)}
              />
            </>
          )}
          <TextField
            label={t(($) => (assignment ? $['roles.endsOnRequired'] : $['roles.endsOn']))}
            type="date"
            value={values.endsOn}
            onChange={(value) => set('endsOn', value)}
          />
          <TextField
            label={t(($) => $['roles.reason'])}
            value={values.reason}
            rows={3}
            onChange={(value) => set('reason', value)}
            maxLength={4000}
          />
          <ErrorMessage error={save.error} />
          <Button
            type="submit"
            disabled={
              save.isPending ||
              !values.reason.trim() ||
              (assignment ? !values.endsOn : !values.profileSlug || !values.startsOn)
            }
          >
            <SaveIcon aria-hidden="true" />
            {t(($) => $['roles.save'])}
          </Button>
        </fieldset>
      </form>
    </RecordPanel>
  );
}
