import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useTranslation, formatDateTime } from '@umbrine/i18n';
import { ContextHelp } from '@umbrine/app-shell/help';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { api } from '../api';
type Level = Awaited<ReturnType<typeof api.skillLevels>>[number];
export function PersonSkillLevels({
  organizationSlug,
  personSlug,
}: {
  organizationSlug: string;
  personSlug: string;
}) {
  const { t } = useTranslation('personnel');
  const { user } = useAccount();
  const query = useQuery({
    queryKey: ['person-skill-levels', user.id, organizationSlug, personSlug],
    queryFn: () => api.skillLevels(organizationSlug, personSlug),
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, Level>[] = [
    {
      id: 'skill',
      header: t(($) => $['skillLevels.skill']),
      accessorKey: 'skillName',
      enableSorting: false,
    },
    {
      id: 'level',
      header: t(($) => $['skillLevels.level']),
      accessorFn: (row) =>
        row.isWithdrawn ? t(($) => $['skillLevels.withdrawn']) : (row.levelLabel ?? ''),
      enableSorting: false,
    },
    {
      id: 'date',
      header: t(($) => $['skillLevels.date']),
      accessorFn: (row) => formatDateTime(row.confirmedAt),
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data ?? [],
    getRowId: (row) => row.skillSlug,
    manualPagination: true,
    manualSorting: true,
  });
  return (
    <section className="space-y-4">
      <div className="flex items-start gap-2">
        <h2>{t(($) => $['skillLevels.title'])}</h2>
        <ContextHelp
          article="growth/performance-reviews"
          section="current-standing"
          label={t(($) => $['skillLevels.title'])}
        />
      </div>
      <p className="text-sm">{t(($) => $['skillLevels.description'])}</p>
      <QueryContent state={query} loading={t(($) => $['skillLevels.loading'])}>
        {(data) =>
          data.length ? (
            <CollectionResults
              table={table}
              label={t(($) => $['skillLevels.title'])}
              identityColumn="skill"
              recordLabel={(row) => row.skillName}
            />
          ) : (
            <p>{t(($) => $['skillLevels.empty'])}</p>
          )
        }
      </QueryContent>
    </section>
  );
}
