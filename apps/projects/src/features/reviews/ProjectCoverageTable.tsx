import { useTable, type ColumnDef } from '@tanstack/react-table';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { TableCell, TableHead, TableRow } from '@umbrine/ui/components/table';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type {
  PersonProjectReportingCoverage,
  ProjectReportingHours,
} from './project-coverage-query';

const hoursColumns = [
  ['awaitingApprovalHours', 'awaitingApproval'],
  ['approvedHours', 'approved'],
  ['lateSubmittedHours', 'lateSubmitted'],
] as const;

export function ProjectCoverageTable({
  people,
  totals,
  hasDeadline,
}: {
  people: PersonProjectReportingCoverage[];
  totals: ProjectReportingHours;
  hasDeadline: boolean;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const duration = (hours: ProjectReportingHours[keyof ProjectReportingHours]) =>
    t(($) => $.hoursAmount, { hours: formatNumber(Number(hours), locale) });
  const hourFields = hasDeadline ? hoursColumns : hoursColumns.slice(0, 2);
  const columns: ColumnDef<typeof collectionTableFeatures, PersonProjectReportingCoverage>[] = [
    {
      accessorKey: 'personName',
      header: t(($) => $.person),
      cell: ({ row }) => (
        <span className="font-medium wrap-break-word">{row.original.personName}</span>
      ),
    },
    ...hourFields.map(
      ([key, label]): ColumnDef<
        typeof collectionTableFeatures,
        PersonProjectReportingCoverage
      > => ({
        id: key,
        header: t(($) => $[label]),
        accessorFn: (person) => person.hours[key],
        cell: ({ row }) => (
          <span className="tabular-nums">{duration(row.original.hours[key])}</span>
        ),
      }),
    ),
    {
      id: 'status',
      header: t(($) => $.status),
      cell: ({ row }) => {
        const { approvedHours, awaitingApprovalHours } = row.original.hours;
        if (Number(awaitingApprovalHours) > 0)
          return <Badge variant="secondary">{t(($) => $.awaitingApproval)}</Badge>;
        if (Number(approvedHours) > 0)
          return <Badge variant="outline">{t(($) => $.reviewedHours)}</Badge>;
        return <span className="text-muted-foreground">{t(($) => $.noSubmittedHours)}</span>;
      },
    },
  ];
  const table = useTable({
    data: people,
    columns,
    features: collectionTableFeatures,
    getRowId: (person) => person.personId,
    manualPagination: true,
    enableSorting: false,
  });

  return (
    <CollectionResults
      table={table}
      label={t(($) => $.projectCoverage)}
      identityColumn="personName"
      recordLabel={(person) => person.personName}
      compact
      footer={{
        renderRows: () => (
          <TableRow aria-label={t(($) => $.projectTotals)}>
            <TableHead scope="row" className="h-9 px-3 py-2">
              {t(($) => $.projectTotals)}
            </TableHead>
            {hourFields.map(([key]) => (
              <TableCell key={key} className="px-3 py-2 font-semibold tabular-nums">
                {duration(totals[key])}
              </TableCell>
            ))}
            <TableCell />
          </TableRow>
        ),
        mobile: (
          <section
            aria-label={t(($) => $.projectTotals)}
            className="border-t border-border px-3 pt-2"
          >
            <dl className="m-0 flex flex-wrap gap-3 text-xs">
              {hourFields.map(([key, label]) => (
                <div key={key}>
                  <dt className="text-muted-foreground">{t(($) => $[label])}</dt>
                  <dd className="m-0 font-semibold tabular-nums">{duration(totals[key])}</dd>
                </div>
              ))}
            </dl>
          </section>
        ),
      }}
    />
  );
}
