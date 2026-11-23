import { useTranslation } from '@umbrine/i18n';
import { ReportingMonthPicker, useReportingMonth } from '@umbrine/time-reporting-work';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ProjectReviewEntries } from './ProjectReviewEntries';

export function ProjectReviewsView({
  organizationSlug,
  requestedMonth,
  onMonthChange,
}: {
  organizationSlug: string;
  requestedMonth?: string;
  onMonthChange: (month: string) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const reviewAccess = useReportingMonth(organizationSlug);

  return (
    <PageLayout>
      <h1 className="m-0">{t(($) => $.reviews)}</h1>
      <QueryContent state={reviewAccess} loading={t(($) => $.reviewersLoading)}>
        {(period) => {
          if (!period.isReviewer) {
            return (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $.reviewAccessRequired)}
              </p>
            );
          }

          const month = requestedMonth ?? period.month;
          return (
            <>
              <ReportingMonthPicker month={month} onMonthChange={onMonthChange} />
              <ProjectReviewEntries
                key={month}
                organizationSlug={organizationSlug}
                period={{ month, today: period.today }}
              />
            </>
          );
        }}
      </QueryContent>
    </PageLayout>
  );
}
