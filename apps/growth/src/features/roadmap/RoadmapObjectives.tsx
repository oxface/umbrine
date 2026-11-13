import { PlusIcon } from 'lucide-react';
import { useRoadmapOptions } from './useRoadmapOptions';
import { ToggleGroup, ToggleGroupItem } from '@umbrine/ui/components/toggle-group';
import { useEffect, useState } from 'react';
import { Link, useNavigate } from '@tanstack/react-router';
import { useMutation, useQuery, useQueries, useQueryClient } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { Badge } from '@umbrine/ui/components/badge';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ObjectiveWorkspace } from './ObjectiveWorkspace';
import { sharedRoadmapsApi } from '../mentoring/api';
import { ObjectiveEditor } from './ObjectiveEditor';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { roadmapApi, type Baseline, type ObjectiveState } from './api';
const states: ObjectiveState[] = [
  'planned',
  'in-progress',
  'self-completed',
  'accepted',
  'cancelled',
];
export function RoadmapObjectives({
  organizationSlug,
  userId,
  objectiveSlug,
  baselines,
  sharedPersonSlug,
  roadmapId,
  readOnly = false,
}: {
  organizationSlug: string;
  userId: string;
  objectiveSlug?: string;
  baselines: Baseline[];
  sharedPersonSlug?: string;
  roadmapId: string;
  readOnly?: boolean;
}) {
  const { t } = useTranslation('roadmap');
  const { t: reviewText } = useTranslation('objectiveReviews');
  const navigate = useNavigate();
  const list = useServerCollection();
  const writable = !sharedPersonSlug && !readOnly;
  const prefix = sharedPersonSlug
    ? ['growth-shared', userId, organizationSlug, sharedPersonSlug, 'objectives', roadmapId]
    : ['growth-objectives', userId, organizationSlug, roadmapId];
  const loadObjectives = (query: {
    pageIndex: number;
    pageSize: number;
    state?: string;
    skillSlug?: string;
  }) =>
    sharedPersonSlug
      ? sharedRoadmapsApi.objectives(organizationSlug, sharedPersonSlug, { ...query, roadmapId })
      : roadmapApi.objectives(organizationSlug, { ...query, roadmapId });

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
      queryKey: [...prefix, 'count', state],
      queryFn: () => loadObjectives({ pageIndex: 0, pageSize: 1, state }),
      meta: { errorDisplay: 'inline' },
    })),
  });
  const [view, setView] = useState<'cards' | 'table'>('cards');
  const detail = useQuery({
    queryKey: sharedPersonSlug
      ? ['growth-shared', userId, organizationSlug, sharedPersonSlug, 'objective', objectiveSlug]
      : ['growth-objective', userId, organizationSlug, objectiveSlug],
    queryFn: () =>
      sharedPersonSlug
        ? sharedRoadmapsApi.objective(organizationSlug, sharedPersonSlug, objectiveSlug!)
        : roadmapApi.objective(organizationSlug, objectiveSlug!),
    enabled: !!objectiveSlug,
    select: (record) => {
      if (record.roadmapId !== roadmapId) throw new Error(t(($) => $.unavailable));
      return record;
    },
    meta: { errorDisplay: 'inline' },
  });
  const openObjective = (slug?: string) =>
    sharedPersonSlug
      ? navigate({
          to: '/organizations/$organizationSlug/shared-roadmaps/$personSlug',
          params: { organizationSlug, personSlug: sharedPersonSlug },
          search: (previous) => ({
            ...previous,
            roadmap: roadmapId,
            tab: 'objectives',
            objective: slug,
          }),
        })
      : navigate({
          to: '/organizations/$organizationSlug/roadmap',
          params: { organizationSlug },
          search: (previous) => ({
            ...previous,
            roadmap: roadmapId,
            tab: 'objectives',
            objective: slug,
          }),
        });
  const [skill, setSkill] = useState('');
  const query = useQuery({
    queryKey: [...prefix, list.page, list.state, skill],
    queryFn: () =>
      loadObjectives({
        pageIndex: list.page.pageIndex,
        pageSize: list.page.pageSize,
        state: list.state || undefined,
        skillSlug: skill || undefined,
      }),
    meta: { errorDisplay: 'inline' },
  });
  type Row = NonNullable<typeof query.data>['items'][number];
  const name = (row: Row) => row.title || t(($) => $.untitled);
  const recordLink = (row: Row) =>
    sharedPersonSlug ? (
      <Link
        className="block wrap-break-word font-medium text-primary hover:underline"
        to="/organizations/$organizationSlug/shared-roadmaps/$personSlug"
        params={{ organizationSlug, personSlug: sharedPersonSlug }}
        search={{ roadmap: roadmapId, tab: 'objectives', objective: row.slug }}
      >
        {name(row)}
      </Link>
    ) : (
      <Link
        className="block wrap-break-word font-medium text-primary hover:underline"
        to="/organizations/$organizationSlug/roadmap"
        params={{ organizationSlug }}
        search={{ roadmap: roadmapId, tab: 'objectives', objective: row.slug }}
      >
        {name(row)}
      </Link>
    );

  const columns: ColumnDef<typeof collectionTableFeatures, Row>[] = [
    { id: 'title', header: t(($) => $.objectiveTitle), accessorFn: name, enableSorting: false },
    {
      id: 'state',
      header: t(($) => $.state),
      accessorFn: (row) =>
        row.assessmentStatus && row.assessmentStatus !== 'Draft'
          ? `${t(($) => $[row.state])} · ${reviewText(($) => $[row.assessmentStatus!])}`
          : t(($) => $[row.state]),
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
        {writable && (
          <CreateObjective
            roadmapId={roadmapId}
            organizationSlug={organizationSlug}
            onCreated={openObjective}
          />
        )}
      </div>
      <p className="text-sm text-muted-foreground">
        {t(($) => (!writable ? $.backlogReadHelp : $.backlogHelp))}
      </p>
      <div
        className="grid grid-cols-2 gap-3 lg:grid-cols-5"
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
      {!sharedPersonSlug && (
        <SkillFilter
          organizationSlug={organizationSlug}
          value={skill}
          onChange={(value) => {
            setSkill(value);
            list.setPageIndex(0);
          }}
        />
      )}
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(data) => (
          <div className="overflow-hidden rounded-xl border border-border bg-card">
            {data.items.length ? (
              view === 'cards' ? (
                <div className="grid gap-4 p-4 md:grid-cols-2 xl:grid-cols-3">
                  {data.items.map((row) => (
                    <Card key={row.slug} className="min-w-0">
                      <CardContent className="space-y-4 p-4">
                        <Badge variant="secondary" className="h-auto whitespace-normal">
                          {t(($) => $[row.state])}
                        </Badge>
                        {row.assessmentStatus &&
                          row.assessmentStatus !== 'Draft' &&
                          row.state !== 'accepted' && (
                            <Badge variant="outline">
                              {reviewText(($) => $[row.assessmentStatus!])}
                            </Badge>
                          )}
                        {recordLink(row)}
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
                  selectedRecordId={objectiveSlug}
                  recordLink={recordLink}
                />
              )
            ) : (
              <p className="p-6">{t(($) => $.emptyObjectives)}</p>
            )}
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
      {objectiveSlug && (
        <RecordPanel
          title={detail.data?.content.title || t(($) => $.untitled)}
          description={
            detail.data?.state === 'accepted'
              ? reviewText(($) => $.authorityHelp)
              : t(($) => $.selfReported)
          }
          guardClose={false}
          onClose={() => {
            void openObjective();
          }}
        >
          <QueryContent state={detail} loading={t(($) => $.loading)}>
            {(objective) =>
              sharedPersonSlug ? (
                <ObjectiveWorkspace
                  organizationSlug={organizationSlug}
                  userId={userId}
                  sharedPersonSlug={sharedPersonSlug}
                  objective={objective}
                  readOnly
                />
              ) : (
                <ObjectiveEditor
                  key={objectiveSlug}
                  organizationSlug={organizationSlug}
                  userId={userId}
                  baselines={baselines}
                  initial={objective}
                  readOnly={readOnly}
                />
              )
            }
          </QueryContent>
        </RecordPanel>
      )}
    </section>
  );
}

function CreateObjective({
  roadmapId,
  organizationSlug,
  onCreated,
}: {
  organizationSlug: string;
  roadmapId: string;
  onCreated: (slug: string) => Promise<void>;
}) {
  const { t } = useTranslation('roadmap');
  const client = useQueryClient();
  const create = useMutation({
    mutationFn: () => roadmapApi.createObjective(organizationSlug, roadmapId),
    onSuccess: async (record) => {
      await client.invalidateQueries({ queryKey: ['growth-objectives'] });
      await onCreated(record.slug);
    },
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div>
      <Button disabled={create.isPending} onClick={() => create.mutate()}>
        <PlusIcon aria-hidden="true" />
        {t(($) => $.newObjective)}
      </Button>
      <ErrorMessage error={create.error} />
    </div>
  );
}
function SkillFilter({
  organizationSlug,
  value,
  onChange,
}: {
  organizationSlug: string;
  value: string;
  onChange: (value: string) => void;
}) {
  const { t } = useTranslation('roadmap');
  const picker = useRoadmapOptions(organizationSlug, 'skills');
  return (
    <div className="max-w-xl">
      <ErrorMessage error={picker.query.error} />
      <FieldSelect
        label={t(($) => $.skillFilter)}
        {...picker.field}
        value={value}
        options={[
          { value: '', label: t(($) => $.allSkills) },
          ...picker.items.map((item) => ({ value: item.slug, label: item.name })),
        ]}
        onChange={onChange}
      />
    </div>
  );
}
