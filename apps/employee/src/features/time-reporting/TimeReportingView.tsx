import { useTranslation } from '@umbrine/i18n';
import { ReportingMonthPicker, useReportingMonth } from '@umbrine/time-reporting-work';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { MyTimeEntries } from './MyTimeEntries';

export function TimeReportingView({
  organizationSlug,
  requestedMonth,
  onMonthChange,
}: {
  organizationSlug: string;
  requestedMonth?: string;
  onMonthChange: (month: string) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const reportingMonth = useReportingMonth(organizationSlug, requestedMonth);

  return (
    <PageLayout>
      <h1 className="m-0">{t(($) => $.title)}</h1>
      <QueryContent state={reportingMonth} loading={t(($) => $.monthLoading)}>
        {(period) => (
          <>
            <ReportingMonthPicker month={period.month} onMonthChange={onMonthChange} />
            <MyTimeEntries
              key={period.month}
              organizationSlug={organizationSlug}
              period={period}
              onMonthChange={onMonthChange}
            />
          </>
        )}
      </QueryContent>
    </PageLayout>
  );
}
