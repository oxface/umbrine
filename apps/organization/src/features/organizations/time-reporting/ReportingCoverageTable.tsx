import { useTable, type ColumnDef } from '@tanstack/react-table';
import { ReportingDeadlineBadge } from '@umbrine/time-reporting-work';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { PersonReportingCoverage } from './api';
import { ReportingMonthClosureCell } from './ReportingMonthClosureCell';

const hoursColumns = [
  ['expectedHours', 'expectedHours'],
  ['submittedWorkHours', 'submittedWorkHours'],
  ['acceptedAbsenceHours', 'acceptedAbsenceHours'],
  ['pendingLeaveHours', 'leavePending'],
  ['unreportedHours', 'unreportedHours'],
] as const;

export function ReportingCoverageTable({
  people,
  showDeadline,
  organizationSlug,
  month,
  canClose,
}: {
  people: PersonReportingCoverage[];
  showDeadline: boolean;
  organizationSlug: string;
  month?: string;
  canClose: boolean;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const columns: ColumnDef<typeof collectionTableFeatures, PersonReportingCoverage>[] = [
    {
      accessorKey: 'personName',
      header: t(($) => $.person),
      cell: ({ row }) => (
        <div className="min-w-0">
          <span className="font-medium wrap-break-word">{row.original.personName}</span>
          {row.original.coverage.hasUnmappedAbsence && (
            <p className="m-0 text-xs text-muted-foreground">{t(($) => $.coverageUnmapped)}</p>
          )}
        </div>
      ),
    },
    ...hoursColumns.map(
      ([key, label]): ColumnDef<typeof collectionTableFeatures, PersonReportingCoverage> => ({
        id: key,
        header: t(($) => $[label]),
        accessorFn: (row) => row.coverage[key],
        cell: ({ row }) => {
          const coverage = row.original.coverage;
          const provisionalHours = Number(coverage.submittedProvisionalHours);
          return (
            <div className="tabular-nums">
              {t(($) => $.hoursAmount, {
                hours: formatNumber(Number(coverage[key]), locale),
              })}
              {key === 'submittedWorkHours' && provisionalHours > 0 && (
                <p className="m-0 text-xs text-muted-foreground">
                  {t(($) => $.provisionalHoursAmount, {
                    hours: formatNumber(provisionalHours, locale),
                  })}
                </p>
              )}
            </div>
          );
        },
      }),
    ),
  ];
  if (showDeadline)
    columns.push({
      id: 'deadline',
      header: t(($) => $.deadlineStatus),
      cell: ({ row }) => {
        const status = row.original.coverage.deadlineStatus;
        return status && <ReportingDeadlineBadge status={status} />;
      },
    });
  if (month)
    columns.push({
      id: 'closure',
      header: t(($) => $.monthClosure),
      cell: ({ row }) => (
        <ReportingMonthClosureCell
          key={month}
          organizationSlug={organizationSlug}
          month={month}
          person={row.original}
          canClose={canClose}
        />
      ),
    });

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
      label={t(($) => $.coverage)}
      identityColumn="personName"
      recordLabel={(person) => person.personName}
      compact
    />
  );
}
