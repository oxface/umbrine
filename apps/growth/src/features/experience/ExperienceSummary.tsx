import { Link } from '@tanstack/react-router';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation, formatDateTime } from '@umbrine/i18n';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { ExperienceWorkspace } from './api';

export function ExperienceSummary({
  workspace,
  organizationSlug,
}: {
  workspace: ExperienceWorkspace;
  organizationSlug: string;
}) {
  const { t } = useTranslation('experience');
  const slugs = [
    ...new Set([
      ...workspace.claimed.map((s) => s.skillSlug),
      ...workspace.confirmed.map((s) => s.skillSlug),
    ]),
  ];
  const rows = slugs.map((slug) => ({
    slug,
    claim: workspace.claimed.find((s) => s.skillSlug === slug),
    confirmation: workspace.confirmed.find((s) => s.skillSlug === slug),
  }));
  type Row = (typeof rows)[number];
  const columns: ColumnDef<typeof collectionTableFeatures, Row>[] = [
    {
      id: 'skill',
      header: t(($) => $.skill),
      accessorFn: (row) => row.claim?.skillName ?? row.confirmation?.skillName ?? row.slug,
      enableSorting: false,
    },
    {
      id: 'months',
      header: t(($) => $.months),
      accessorFn: (row) => String(row.claim?.activeMonths ?? '—'),
      enableSorting: false,
    },
    {
      id: 'claimed',
      header: t(($) => $.claimed),
      accessorFn: (row) => String(row.claim?.xp ?? '—'),
      enableSorting: false,
    },
    {
      id: 'confirmed',
      header: t(($) => $.confirmed),
      enableSorting: false,
      cell: ({ row }) =>
        row.original.confirmation ? (
          <div>
            <p>{row.original.confirmation.xp}</p>
            <p className="text-xs text-muted-foreground">
              {t(($) => $.confirmedPolicy, {
                revision: row.original.confirmation.policy.revision,
                months: row.original.confirmation.policy.activeMonthsPerXp,
              })}
            </p>
          </div>
        ) : (
          '—'
        ),
    },
    {
      id: 'source',
      header: t(($) => $.source),
      enableSorting: false,
      cell: ({ row }) =>
        row.original.confirmation ? (
          <Link
            className="text-primary underline"
            to="/organizations/$organizationSlug/performance-reviews/$reviewId"
            params={{ organizationSlug, reviewId: row.original.confirmation.reviewId }}
          >
            {formatDateTime(row.original.confirmation.confirmedAt)}
          </Link>
        ) : (
          <span className="text-sm text-muted-foreground">{t(($) => $.noConfirmed)}</span>
        ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: rows,
    columns,
    getRowId: (row) => row.slug,
    manualSorting: true,
    manualPagination: true,
  });
  return (
    <section className="space-y-4">
      <p className="text-sm text-muted-foreground">{t(($) => $.overlapHelp)}</p>
      {workspace.policy ? (
        <p className="text-sm">
          {t(($) => $.appliedPolicy, {
            revision: workspace.policy.revision,
            months: workspace.policy.activeMonthsPerXp,
          })}
        </p>
      ) : (
        <p>{t(($) => $.noPolicy)}</p>
      )}
      <div className="overflow-hidden rounded-lg border border-border">
        <CollectionResults
          table={table}
          label={t(($) => $.summary)}
          identityColumn="skill"
          recordLabel={(row) => row.claim?.skillName ?? row.confirmation?.skillName ?? row.slug}
        />
      </div>
    </section>
  );
}
