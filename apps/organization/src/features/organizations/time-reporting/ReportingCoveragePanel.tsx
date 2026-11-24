import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { ReportingDeadlineTime } from '@umbrine/time-reporting-work';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { TextField } from '@umbrine/ui/components/text-field';
import {
  listPeopleReportingCoverage,
  reportingCoverageKey,
  type ReportingCoveragePeriod,
} from './api';
import { ReportingCoverageTable } from './ReportingCoverageTable';

export type PeopleCoverageLocation = { period: ReportingCoveragePeriod; date?: string };

export function ReportingCoveragePanel({
  organizationSlug,
  canClose,
  initial,
}: {
  organizationSlug: string;
  canClose: boolean;
  initial?: PeopleCoverageLocation;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const { user } = useAccount();
  const [period, setPeriod] = useState<ReportingCoveragePeriod>(initial?.period ?? 'Month');
  const [date, setDate] = useState(initial?.date);
  const [page, setPage] = useState({ index: 0, size: 25 });
  const coverageQuery = useQuery({
    queryKey: [...reportingCoverageKey(user.id, organizationSlug), period, date, page],
    queryFn: () =>
      listPeopleReportingCoverage(organizationSlug, {
        period,
        date,
        pageIndex: page.index,
        pageSize: page.size,
      }),
    meta: { errorDisplay: 'inline' },
  });
  const dateFormatter = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const formatDay = (value: string) => dateFormatter.format(new Date(`${value}T00:00:00Z`));

  return (
    <Card size="sm">
      <CardContent className="space-y-3">
        <CollectionToolbar className="items-end gap-3">
          <FieldSelect
            label={t(($) => $.timeSpan)}
            labelSize="sm"
            value={period}
            options={[
              { value: 'Month', label: t(($) => $.month) },
              { value: 'Week', label: t(($) => $.week) },
            ]}
            onChange={(value) => {
              if (value !== 'Month' && value !== 'Week') return;
              setPeriod(value);
              setPage((current) => ({ ...current, index: 0 }));
            }}
          />
          <TextField
            type="date"
            label={t(($) => $.coverageDate)}
            value={date ?? coverageQuery.data?.today ?? ''}
            min="0001-01-01"
            max="9999-12-31"
            onChange={(value) => {
              setDate(value || undefined);
              setPage((current) => ({ ...current, index: 0 }));
            }}
          />
        </CollectionToolbar>
        <QueryContent state={coverageQuery} loading={t(($) => $.coverageLoading)}>
          {({ startsOn, endsOn, people, deadline }) => (
            <>
              <div className="flex flex-wrap gap-x-3 gap-y-1 text-xs text-muted-foreground">
                <p className="m-0">
                  {t(($) => $.datesInView, { start: formatDay(startsOn), end: formatDay(endsOn) })}
                </p>
                {deadline && <ReportingDeadlineTime deadline={deadline} />}
              </div>
              {people.items.length > 0 ? (
                <ReportingCoverageTable
                  people={people.items}
                  showDeadline={Boolean(deadline)}
                  organizationSlug={organizationSlug}
                  month={period === 'Month' ? startsOn : undefined}
                  canClose={canClose}
                />
              ) : (
                <p className="m-0 text-sm text-muted-foreground">{t(($) => $.coverageNoPeople)}</p>
              )}
              {people.items.length > 0 && (
                <CollectionPagination
                  total={Number(people.totalCount)}
                  pageIndex={Number(people.pageIndex)}
                  pageSize={page.size}
                  onPageChange={(index) => setPage((current) => ({ ...current, index }))}
                  onPageSizeChange={(size) => setPage({ index: 0, size })}
                />
              )}
            </>
          )}
        </QueryContent>
      </CardContent>
    </Card>
  );
}
