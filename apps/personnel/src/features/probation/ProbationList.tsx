import { useState } from 'react';
import { Link, useNavigate } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { PlusIcon, Settings2Icon } from 'lucide-react';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useTranslation } from '@umbrine/i18n';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { usePersonnelPermissions } from '../people/usePersonnelPermissions';
import { ApplyProbationPresetPanel, type ProbationEmployment } from './ApplyProbationPresetPanel';
import { probationApi, type CaseSummary } from './api';
import { useProbationQueries } from './useProbationQueries';

export function ProbationList({
  organizationSlug,
  handoff,
}: {
  organizationSlug: string;
  handoff?: ProbationEmployment;
}) {
  const { t } = useTranslation('personnel');
  const navigate = useNavigate();
  const [applying, setApplying] = useState(!!handoff);
  const { cases, acceptCase } = useProbationQueries(organizationSlug);
  const query = useQuery({
    queryKey: cases,
    queryFn: () => probationApi.cases(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const { query: permissions } = usePersonnelPermissions(organizationSlug);
  const canPrepare =
    !permissions.error && permissions.data?.includes('personnel.probation.prepare');
  const canMaintain =
    !permissions.error && permissions.data?.includes('personnel.probation.maintain-presets');
  const columns: ColumnDef<typeof collectionTableFeatures, CaseSummary>[] = [
    {
      id: 'person',
      header: t(($) => $['probation.employee']),
      accessorKey: 'personName',
    },
    {
      id: 'status',
      header: t(($) => $['probation.status']),
      accessorFn: (row) => t(($) => $[`probation.${row.outcome ?? row.state}`]),
    },
    {
      id: 'start',
      header: t(($) => $['probation.start']),
      accessorKey: 'startOn',
    },
    {
      id: 'end',
      header: t(($) => $['probation.end']),
      accessorKey: 'endOn',
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data ?? [],
    getRowId: (row) => row.id,
    manualPagination: true,
    manualSorting: true,
    enableSorting: false,
  });

  return (
    <div className="space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-start gap-2">
          <h1 className="m-0">{t(($) => $['probation.title'])}</h1>
          <ContextHelp article="personnel/probation" label={t(($) => $['probation.title'])} />
        </div>
        <div className="flex flex-wrap gap-2">
          {canMaintain && (
            <Link
              to="/organizations/$organizationSlug/probation/presets"
              params={{ organizationSlug }}
              className={buttonVariants({ variant: 'outline' })}
            >
              <Settings2Icon aria-hidden="true" />
              {t(($) => $['probation.presets'])}
            </Link>
          )}
          {canPrepare && (
            <Button onClick={() => setApplying(true)}>
              <PlusIcon aria-hidden="true" />
              {t(($) => $['probation.newCase'])}
            </Button>
          )}
        </div>
      </header>
      <QueryContent state={query} loading={t(($) => $['probation.loading'])}>
        {(rows) =>
          rows.length ? (
            <div className="overflow-hidden rounded-lg border border-border">
              <CollectionResults
                table={table}
                label={t(($) => $['probation.title'])}
                identityColumn="person"
                recordLabel={(row) => row.personName}
                recordLink={(row) => (
                  <Link
                    to="/organizations/$organizationSlug/probation/$caseId"
                    params={{ organizationSlug, caseId: row.id }}
                  />
                )}
              />
            </div>
          ) : (
            <p>{t(($) => $['probation.empty'])}</p>
          )
        }
      </QueryContent>
      {applying && canPrepare && (
        <ApplyProbationPresetPanel
          organizationSlug={organizationSlug}
          handoff={handoff}
          onClose={() => setApplying(false)}
          onCreated={(data) => {
            acceptCase(data);
            setApplying(false);
            void navigate({
              to: '/organizations/$organizationSlug/probation/$caseId',
              params: { organizationSlug, caseId: data.case.id },
              ignoreBlocker: true,
            });
          }}
        />
      )}
    </div>
  );
}
