import { useId } from 'react';
import {
  formatWorkDate,
  ReportingDeadlineBadge,
  ReportingDeadlineTime,
  useReportingCoverage,
  type ReportingCoveragePeriod,
} from '@umbrine/time-reporting-work';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';

export function MyReportingCoverage({
  organizationSlug,
  period,
  date,
}: {
  organizationSlug: string;
  period: ReportingCoveragePeriod;
  date: string;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const id = useId();
  const query = useReportingCoverage(organizationSlug, period, date);

  return (
    <section aria-labelledby={id} className="space-y-2 border-b border-border pb-3">
      <QueryContent state={query} loading={t(($) => $.coverageLoading)}>
        {({ startsOn, endsOn, coverage, deadline }) => {
          const totals = [
            { label: 'expectedHours', value: coverage.expectedHours },
            { label: 'submittedWorkHours', value: coverage.submittedWorkHours },
            { label: 'acceptedAbsenceHours', value: coverage.acceptedAbsenceHours },
            { label: 'leavePending', value: coverage.pendingLeaveHours },
            { label: 'unreportedHours', value: coverage.unreportedHours },
          ] as const;

          return (
            <>
              <div className="flex flex-wrap items-baseline gap-x-3 gap-y-1">
                <h3 id={id} className="m-0 text-sm font-semibold">
                  {t(($) => $.coverage)}
                </h3>
                <p className="m-0 text-xs text-muted-foreground">
                  {t(($) => $.datesInView, {
                    start: formatWorkDate(locale, startsOn),
                    end: formatWorkDate(locale, endsOn),
                  })}
                  {' · '}
                  {t(($) => $.allProjects)}
                </p>
                {deadline && (
                  <div className="flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
                    <ReportingDeadlineTime deadline={deadline} />
                    {coverage.deadlineStatus && (
                      <ReportingDeadlineBadge status={coverage.deadlineStatus} />
                    )}
                  </div>
                )}
              </div>
              <dl className="m-0 grid grid-cols-2 gap-x-3 gap-y-2 rounded-lg bg-muted/50 px-3 py-2 text-sm sm:grid-cols-5">
                {totals.map(({ label, value }) => (
                  <div className="min-w-0" key={label}>
                    <dt className="text-xs text-muted-foreground">{t(($) => $[label])}</dt>
                    <dd className="m-0 font-semibold tabular-nums">
                      {t(($) => $.hoursAmount, { hours: formatNumber(Number(value), locale) })}
                      {label === 'submittedWorkHours' &&
                        Number(coverage.submittedProvisionalHours) > 0 && (
                          <span className="block text-xs font-normal text-muted-foreground">
                            {t(($) => $.provisionalHoursAmount, {
                              hours: formatNumber(
                                Number(coverage.submittedProvisionalHours),
                                locale,
                              ),
                            })}
                          </span>
                        )}
                    </dd>
                  </div>
                ))}
              </dl>
              {coverage.hasUnmappedAbsence && (
                <p role="status" className="m-0 text-xs text-muted-foreground">
                  {t(($) => $.unmappedAbsence)}
                </p>
              )}
            </>
          );
        }}
      </QueryContent>
    </section>
  );
}
