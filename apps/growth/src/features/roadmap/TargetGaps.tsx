import { ListChecksIcon } from 'lucide-react';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { Button } from '@umbrine/ui/components/button';
import { useState } from 'react';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { SkillReference } from './SkillMapping';
import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { GapIndicator } from './GapIndicator';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { roadmapApi, type Baseline, type Requirement } from './api';
import { sharedRoadmapsApi } from '../mentoring/api';
import { planningGap } from './planning-gap';

export function TargetGaps({
  sharedPersonSlug,
  organizationSlug,
  requirements,
  baselines,
}: {
  sharedPersonSlug?: string;
  organizationSlug: string;
  requirements: Requirement[];
  baselines: Baseline[];
}) {
  const { t } = useTranslation('roadmap');
  const [pagination, setPagination] = useState({ pageIndex: 0, pageSize: 10 });
  const pageIndex = Math.min(
    pagination.pageIndex,
    Math.max(0, Math.ceil(requirements.length / pagination.pageSize) - 1),
  );
  const [selected, setSelected] = useState<Requirement | null>(null);
  const columns: ColumnDef<typeof collectionTableFeatures, Requirement>[] = [
    {
      id: 'skill',
      header: t(($) => $.requirements),
      cell: ({ row }) => (
        <GapCell
          sharedPersonSlug={sharedPersonSlug}
          organizationSlug={organizationSlug}
          requirement={row.original}
          baselines={baselines}
          part="name"
        />
      ),
      enableSorting: false,
    },
    {
      id: 'baseline',
      header: t(($) => $.baselineColumn),
      cell: ({ row }) => (
        <GapCell
          sharedPersonSlug={sharedPersonSlug}
          organizationSlug={organizationSlug}
          requirement={row.original}
          baselines={baselines}
          part="baseline"
        />
      ),
      enableSorting: false,
    },
    {
      id: 'target',
      header: t(($) => $.targetColumn),
      cell: ({ row }) => (
        <GapCell
          sharedPersonSlug={sharedPersonSlug}
          organizationSlug={organizationSlug}
          requirement={row.original}
          baselines={baselines}
          part="target"
        />
      ),
      enableSorting: false,
    },
    {
      id: 'details',
      header: t(($) => $.requirements),
      cell: ({ row }) => (
        <Button variant="outline" onClick={() => setSelected(row.original)}>
          <ListChecksIcon aria-hidden="true" />
          {t(($) => $.viewRequirements)}
        </Button>
      ),
      enableSorting: false,
    },
    {
      id: 'gap',
      header: t(($) => $.gapColumn),
      cell: ({ row }) => (
        <GapCell
          sharedPersonSlug={sharedPersonSlug}
          organizationSlug={organizationSlug}
          requirement={row.original}
          baselines={baselines}
          part="gap"
        />
      ),
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: requirements,
    columns,
    getRowId: (row) => row.skillSlug,
    state: { pagination: { ...pagination, pageIndex } },
    onPaginationChange: setPagination,
  });
  return (
    <section className="space-y-3">
      <h2>{t(($) => $.gaps)}</h2>
      <p className="text-sm text-muted-foreground">{t(($) => $.gapsHelp)}</p>
      <div className="overflow-hidden rounded-xl border border-border">
        <CollectionResults
          table={table}
          label={t(($) => $.gaps)}
          identityColumn="skill"
          recordLabel={(row) => row.skillSlug}
        />
        <CollectionPagination
          total={requirements.length}
          pageIndex={pageIndex}
          pageSize={pagination.pageSize}
          onPageChange={(index) => setPagination((previous) => ({ ...previous, pageIndex: index }))}
          onPageSizeChange={(pageSize) => setPagination({ pageIndex: 0, pageSize })}
        />
      </div>
      {selected && (
        <RecordPanel
          title={t(($) => $.gaps)}
          description={t(($) => $.gapsHelp)}
          onClose={() => setSelected(null)}
        >
          <h3>{t(($) => $.targetColumn)}</h3>
          <SkillReference
            sharedPersonSlug={sharedPersonSlug}
            organizationSlug={organizationSlug}
            requirement={selected}
            defaultOpen
          />
          <h3>{t(($) => $.baselineColumn)}</h3>
          {baselines.some((item) => item.skillSlug === selected.skillSlug) ? (
            baselines
              .filter((item) => item.skillSlug === selected.skillSlug)
              .map((item) => (
                <SkillReference
                  key={item.skillSlug}
                  sharedPersonSlug={sharedPersonSlug}
                  organizationSlug={organizationSlug}
                  requirement={{ ...item, pointKey: null }}
                />
              ))
          ) : (
            <p>{t(($) => $.noBaseline)}</p>
          )}
        </RecordPanel>
      )}
    </section>
  );
}
function GapCell({
  sharedPersonSlug,
  organizationSlug,
  requirement,
  baselines,
  part,
}: {
  sharedPersonSlug?: string;
  organizationSlug: string;
  requirement: Requirement;
  baselines: Baseline[];
  part: 'name' | 'baseline' | 'target' | 'gap';
}) {
  const { t } = useTranslation('roadmap');
  const { user } = useAccount();
  const baseline = baselines.find((item) => item.skillSlug === requirement.skillSlug);
  const query = useQuery({
    queryKey: [
      ...(sharedPersonSlug
        ? ['growth-shared', user.id, organizationSlug, sharedPersonSlug, 'skill']
        : ['roadmap-skill-source', user.id, organizationSlug]),
      requirement.skillSlug,
      Number(requirement.revision),
    ],
    queryFn: () =>
      sharedPersonSlug
        ? sharedRoadmapsApi.skill(
            organizationSlug,
            sharedPersonSlug,
            requirement.skillSlug,
            requirement.revision,
          )
        : roadmapApi.skill(organizationSlug, requirement.skillSlug, requirement.revision),
    meta: { errorDisplay: 'inline' },
  });
  const previous = useQuery({
    queryKey: [
      ...(sharedPersonSlug
        ? ['growth-shared', user.id, organizationSlug, sharedPersonSlug, 'skill']
        : ['roadmap-skill-source', user.id, organizationSlug]),
      requirement.skillSlug,
      Number(baseline?.revision ?? requirement.revision),
    ],
    queryFn: () =>
      sharedPersonSlug
        ? sharedRoadmapsApi.skill(
            organizationSlug,
            sharedPersonSlug,
            requirement.skillSlug,
            baseline?.revision ?? requirement.revision,
          )
        : roadmapApi.skill(
            organizationSlug,
            requirement.skillSlug,
            baseline?.revision ?? requirement.revision,
          ),
    enabled: !!baseline && part === 'baseline',
    meta: { errorDisplay: 'inline' },
  });
  if (query.error || (part === 'baseline' && previous.error))
    return <ErrorMessage error={query.error ?? previous.error} />;
  if (!query.data) return <span role="status">{t(($) => $.loading)}</span>;
  const content = query.data.content;
  const gap = planningGap(requirement, baseline, content.levels);
  if (part === 'name') return <span className="font-medium">{content.name}</span>;
  if (part === 'target')
    return content.levels.find((level) => level.key === requirement.levelKey)?.label;
  if (part === 'baseline')
    return baseline ? (
      <span>
        {previous.data?.content.levels.find((level) => level.key === baseline.levelKey)?.label ??
          t(($) => $.loading)}{' '}
        · {baseline.assessedOn}
      </span>
    ) : (
      t(($) => $.noBaseline)
    );
  return <GapIndicator gap={gap} />;
}
