import { PlusIcon, RefreshCwIcon } from 'lucide-react';
import { useRoadmapOptions } from './useRoadmapOptions';
import { ToggleGroup, ToggleGroupItem } from '@umbrine/ui/components/toggle-group';
import { useEffect, useState } from 'react';
import { Link, useNavigate } from '@tanstack/react-router';
import { useMutation, useQuery, useQueries } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { Badge } from '@umbrine/ui/components/badge';
import { ObjectiveEditor } from './ObjectiveEditor';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { roadmapApi, type Baseline, type ObjectiveState } from './api';
const states: ObjectiveState[] = ['planned', 'in-progress', 'self-completed', 'cancelled'];
export function RoadmapObjectives({
  organizationSlug,
  userId,
  objectiveSlug,
  baselines,
}: {
  organizationSlug: string;
  userId: string;
  objectiveSlug?: string;
  baselines: Baseline[];
}) {
  const { t } = useTranslation('roadmap');
  const navigate = useNavigate();
  const list = useServerCollection();
  const [today, setToday] = useState(() => new Date().toLocaleDateString('en-CA'));
  useEffect(() => {
    const timer = window.setInterval(
      () => setToday(new Date().toLocaleDateString('en-CA')),
      60_000,
    );
    return () => window.clearInterval(timer);
  }, []);
  const totals = useQueries({
    queries: states.map((state) => ({
      queryKey: ['growth-objectives', userId, organizationSlug, 'count', state],
      queryFn: () => roadmapApi.objectives(organizationSlug, { pageIndex: 0, pageSize: 1, state }),
      meta: { errorDisplay: 'inline' },
    })),
  });
  const [view, setView] = useState<'cards' | 'table'>('cards');
  const detail = useQuery({
    queryKey: ['growth-objective', userId, organizationSlug, objectiveSlug],
    queryFn: () => roadmapApi.objective(organizationSlug, objectiveSlug!),
    enabled: !!objectiveSlug,
    meta: { errorDisplay: 'inline' },
  });
  const openObjective = (slug?: string) =>
    navigate({
      to: '/organizations/$organizationSlug/roadmap',
      params: { organizationSlug },
      search: (previous) => ({ ...previous, tab: 'objectives', objective: slug }),
    });
  const [skill, setSkill] = useState('');
  const picker = useRoadmapOptions(organizationSlug, 'skills');
  const skillOptions = picker.query;
  const query = useQuery({
    queryKey: ['growth-objectives', userId, organizationSlug, list.page, list.state, skill],
    queryFn: () =>
      roadmapApi.objectives(organizationSlug, {
        pageIndex: list.page.pageIndex,
        pageSize: list.page.pageSize,
        state: list.state || undefined,
        skillSlug: skill || undefined,
      }),
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    mutationFn: () => roadmapApi.createObjective(organizationSlug),
    onSuccess: (record) => openObjective(record.slug),
    meta: { errorDisplay: 'inline' },
  });
  type Row = NonNullable<typeof query.data>['items'][number];
  const name = (row: Row) => row.title || t(($) => $.untitled);
  const columns: ColumnDef<typeof collectionTableFeatures, Row>[] = [
    { id: 'title', header: t(($) => $.objectiveTitle), accessorFn: name, enableSorting: false },
    {
      id: 'state',
      header: t(($) => $.state),
      accessorFn: (row) => t(($) => $[row.state]),
      enableSorting: false,
    },
    {
      id: 'due',
      header: t(($) => $.dueOn),
      accessorFn: (row) => row.dueOn ?? '',
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: query.data?.items ?? [],
    columns,
    manualSorting: true,
    manualPagination: true,
    autoResetPageIndex: false,
    rowCount: Number(query.data?.totalCount ?? 0),
    getRowId: (row) => row.slug,
    state: { pagination: list.page },
  });
  return (
    <section className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2>{t(($) => $.objectives)}</h2>
        <Button disabled={create.isPending} onClick={() => create.mutate()}>
          <PlusIcon aria-hidden="true" />
          {t(($) => $.newObjective)}
        </Button>
      </div>
      <p className="text-sm text-muted-foreground">{t(($) => $.backlogHelp)}</p>
      <div
        className="grid grid-cols-2 gap-3 lg:grid-cols-4"
        role="group"
        aria-label={t(($) => $.state)}
      >
        {states.map((state, index) => (
          <Button
            key={state}
            variant={list.state === state ? 'secondary' : 'outline'}
            className="h-auto min-h-16 min-w-0 justify-start gap-3 whitespace-normal p-3 text-left"
            onClick={() => list.setState(list.state === state ? '' : state)}
            aria-pressed={list.state === state}
          >
            <span className="text-2xl font-semibold tabular-nums">
              {totals[index].data?.totalCount ?? '—'}
            </span>
            <span className="text-xs text-muted-foreground">{t(($) => $[state])}</span>
          </Button>
        ))}
      </div>
      <ErrorMessage error={totals.find((result) => result.error)?.error ?? null} />
      <div className="flex gap-2" role="group" aria-label={t(($) => $.objectives)}>
        <ToggleGroup
          aria-label={t(($) => $.viewMode)}
          value={[view]}
          onValueChange={(values) => {
            if (values[0] === 'cards' || values[0] === 'table') setView(values[0]);
          }}
        >
          <ToggleGroupItem value="cards">{t(($) => $.cards)}</ToggleGroupItem>
          <ToggleGroupItem value="table">{t(($) => $.table)}</ToggleGroupItem>
        </ToggleGroup>
      </div>
      <ErrorMessage error={query.error ?? skillOptions.error ?? create.error} />
      <div className="max-w-xl">
        <div className="space-y-3">
          <FieldSelect
            label={t(($) => $.skillFilter)}
            {...picker.field}
            value={skill}
            options={[
              { value: '', label: t(($) => $.allSkills) },
              ...picker.items.map((item) => ({
                value: item.slug,
                label: item.name,
              })),
            ]}
            onChange={(value) => {
              setSkill(value);
              list.setPageIndex(0);
            }}
          />
        </div>
      </div>
      {query.isPending ? (
        <p role="status">{t(($) => $.loading)}</p>
      ) : (
        query.data && (
          <div className="overflow-hidden rounded-xl border border-border bg-card">
            {query.data.items.length ? (
              view === 'cards' ? (
                <div className="grid gap-4 p-4 md:grid-cols-2 xl:grid-cols-3">
                  {query.data.items.map((row) => (
                    <Card key={row.slug} className="min-w-0">
                      <CardContent className="space-y-4 p-4">
                        <Badge variant="secondary" className="h-auto whitespace-normal">
                          {t(($) => $[row.state])}
                        </Badge>
                        <Link
                          className="block wrap-break-word font-medium text-primary hover:underline"
                          to="/organizations/$organizationSlug/roadmap"
                          params={{ organizationSlug }}
                          search={{ tab: 'objectives', objective: row.slug }}
                        >
                          {name(row)}
                        </Link>
                        <p className="text-sm text-muted-foreground">
                          {row.dueOn ?? t(($) => $.noDeadline)}
                        </p>
                        {row.dueOn &&
                          row.dueOn < today &&
                          (row.state === 'planned' || row.state === 'in-progress') && (
                            <Badge variant="destructive">{t(($) => $.overdue)}</Badge>
                          )}
                      </CardContent>
                    </Card>
                  ))}
                </div>
              ) : (
                <CollectionResults
                  table={table}
                  label={t(($) => $.objectives)}
                  identityColumn="title"
                  recordLabel={name}
                  recordLink={(row) => (
                    <Link
                      to="/organizations/$organizationSlug/roadmap"
                      params={{ organizationSlug }}
                      search={{ tab: 'objectives', objective: row.slug }}
                    />
                  )}
                />
              )
            ) : (
              <p className="p-6">{t(($) => $.emptyObjectives)}</p>
            )}
            <CollectionPagination
              total={Number(query.data.totalCount)}
              pageIndex={list.page.pageIndex}
              pageSize={list.page.pageSize}
              onPageChange={list.setPageIndex}
              onPageSizeChange={list.setPageSize}
            />
          </div>
        )
      )}
      {objectiveSlug && (
        <RecordPanel
          title={detail.data?.content.title || t(($) => $.untitled)}
          description={t(($) => $.selfReported)}
          guardClose={false}
          onClose={() => {
            void openObjective();
          }}
        >
          <ErrorMessage error={detail.error} />
          {detail.isPending && <p role="status">{t(($) => $.loading)}</p>}
          {detail.error && (
            <Button variant="outline" onClick={() => void detail.refetch()}>
              <RefreshCwIcon aria-hidden="true" />
              {t(($) => $.refresh)}
            </Button>
          )}
          {detail.data && (
            <ObjectiveEditor
              key={objectiveSlug}
              organizationSlug={organizationSlug}
              userId={userId}
              baselines={baselines}
              initial={detail.data}
            />
          )}
        </RecordPanel>
      )}
    </section>
  );
}
