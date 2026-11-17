import { Link, useNavigate } from '@tanstack/react-router';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { PlusIcon } from 'lucide-react';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useTranslation } from '@umbrine/i18n';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useRoadmapAccess } from '../roadmap/useRoadmapAccess';
import { ExperiencePolicy } from './ExperiencePolicy';
import { ExperienceSummary } from './ExperienceSummary';
import { experienceApi, experienceKey, type Experience } from './api';

export function ExperienceListView({
  organizationSlug,
  personSlug,
}: {
  organizationSlug: string;
  personSlug?: string;
}) {
  const { t } = useTranslation('experience');
  const access = useRoadmapAccess(organizationSlug);
  const allowed = personSlug
    ? (access.query.data?.includes('growth.roadmap.view-assigned') ?? false)
    : access.allowed;
  const maintain = access.query.data?.includes('growth.framework.maintain') ?? false;
  const viewPolicy =
    !personSlug && (maintain || (access.query.data?.includes('growth.framework.view') ?? false));
  const list = useServerCollection();
  const navigate = useNavigate();
  const rows = useQuery({
    queryKey: [
      ...experienceKey(access.userId, organizationSlug),
      personSlug ?? 'own',
      'list',
      list.query,
    ],
    queryFn: () =>
      experienceApi.list(
        organizationSlug,
        list.page.pageIndex,
        list.page.pageSize,
        list.query.search,
        list.state === 'archived',
        personSlug,
      ),
    enabled: allowed,
    meta: { errorDisplay: 'inline' },
  });
  const workspace = useQuery({
    queryKey: [...experienceKey(access.userId, organizationSlug), personSlug ?? 'own', 'workspace'],
    queryFn: () => experienceApi.workspace(organizationSlug, personSlug),
    enabled: allowed,
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    mutationFn: () => experienceApi.create(organizationSlug),
    onSuccess: (record) =>
      navigate({
        to: '/organizations/$organizationSlug/experience/$experienceId',
        params: { organizationSlug, experienceId: record.id },
      }),
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, Experience>[] = [
    {
      id: 'title',
      header: t(($) => $.name),
      accessorFn: (row) => row.content.title,
      enableSorting: false,
    },
    {
      id: 'start',
      header: t(($) => $.startsOn),
      accessorFn: (row) => row.content.startsOn,
      enableSorting: false,
    },
    {
      id: 'end',
      header: t(($) => $.endsOn),
      accessorFn: (row) => row.content.endsOn,
      enableSorting: false,
    },
    {
      id: 'skills',
      header: t(($) => $.skills),
      accessorFn: (row) => row.content.skills.map((s) => s.skillName).join(', '),
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: rows.data?.items ?? [],
    columns,
    getRowId: (row) => row.id,
    manualSorting: true,
    manualPagination: true,
  });
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1>{t(($) => $.title)}</h1>
            <ContextHelp article="growth/experience" label={t(($) => $.title)} />
          </div>
          <p>{t(($) => $.intro)}</p>
        </div>
        {access.allowed && !personSlug && (
          <Button disabled={create.isPending} onClick={() => create.mutate()}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $.new)}
          </Button>
        )}
      </div>
      <ErrorMessage error={access.query.error ?? create.error} />
      {!access.query.isPending && !access.query.error && !allowed && !viewPolicy && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      <RecordTabs
        label={t(($) => $.title)}
        items={[
          ...(allowed
            ? [
                {
                  value: 'entries',
                  label: t(($) => $.entries),
                  content: (
                    <section className="space-y-4">
                      <div className="grid gap-4 sm:grid-cols-2">
                        <TextField
                          label={t(($) => $.search)}
                          value={list.search}
                          onChange={list.setSearch}
                        />
                        <FieldSelect
                          label={t(($) => $.entries)}
                          value={list.state}
                          options={[
                            { value: '', label: t(($) => $.active) },
                            { value: 'archived', label: t(($) => $.archived) },
                          ]}
                          onChange={list.setState}
                        />
                      </div>
                      <QueryContent state={rows} loading={t(($) => $.loading)}>
                        {(data) => (
                          <div className="overflow-hidden rounded-lg border border-border">
                            <CollectionResults
                              table={table}
                              label={t(($) => $.entries)}
                              identityColumn="title"
                              recordLabel={(row) => row.content.title}
                              recordLink={(row) => (
                                <Link
                                  to="/organizations/$organizationSlug/experience/$experienceId"
                                  params={{ organizationSlug, experienceId: row.id }}
                                  search={{ person: personSlug }}
                                />
                              )}
                            />
                            <CollectionPagination
                              total={Number(data.totalCount)}
                              pageIndex={list.page.pageIndex}
                              pageSize={list.page.pageSize}
                              onPageChange={list.setPageIndex}
                              onPageSizeChange={list.setPageSize}
                            />
                          </div>
                        )}
                      </QueryContent>
                    </section>
                  ),
                },
                {
                  value: 'summary',
                  label: t(($) => $.summary),
                  content: (
                    <QueryContent state={workspace} loading={t(($) => $.loading)}>
                      {(data) => (
                        <ExperienceSummary workspace={data} organizationSlug={organizationSlug} />
                      )}
                    </QueryContent>
                  ),
                },
              ]
            : []),
          ...(viewPolicy
            ? [
                {
                  value: 'policy',
                  label: t(($) => $.policy),
                  content: (
                    <ExperiencePolicy
                      organizationSlug={organizationSlug}
                      userId={access.userId}
                      editable={maintain}
                    />
                  ),
                },
              ]
            : []),
        ]}
      />
    </div>
  );
}
