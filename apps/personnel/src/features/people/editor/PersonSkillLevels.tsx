import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation, formatDateTime } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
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
  const locale = useLocale();
  const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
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
      id: 'source',
      header: t(($) => $['skillLevels.source']),
      enableSorting: false,
      cell: ({ row }) => {
        const baseline = row.original.historicalBaseline;
        return baseline ? (
          <div className="grid gap-1">
            <Badge variant="secondary">{t(($) => $['skillLevels.baselineSource'])}</Badge>
            <span>{baseline.sourceName}</span>
            <span className="text-sm text-muted-foreground">
              {t(($) => $['skillLevels.baselineDate'], {
                date: date.format(new Date(baseline.assessedOn)),
              })}
              {' · '}
              {t(($) => $['skillLevels.originalRating'], { rating: baseline.originalRating })}
            </span>
            <span className="text-sm text-muted-foreground">
              {t(($) => $['skillLevels.baselineReviewer'], { name: baseline.confirmedBy })}
            </span>
          </div>
        ) : (
          t(($) => $['skillLevels.nativeSource'])
        );
      },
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
              columnWidths={{ skill: '24%', level: '16%', source: '42%', date: '18%' }}
            />
          ) : (
            <p>{t(($) => $['skillLevels.empty'])}</p>
          )
        }
      </QueryContent>
    </section>
  );
}
