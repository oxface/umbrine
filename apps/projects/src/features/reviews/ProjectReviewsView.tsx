import { useTranslation } from '@umbrine/i18n';
import {
  ReportingMonthPicker,
  useReportingMonth,
  workDateInReportingMonth,
} from '@umbrine/time-reporting-work';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { ProjectCoveragePanel } from './ProjectCoveragePanel';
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
            <RecordTabs
              label={t(($) => $.reviews)}
              items={[
                {
                  value: 'entries',
                  label: t(($) => $.reviewEntriesTab),
                  content: (
                    <div className="grid gap-4">
                      <div>
                        <ReportingMonthPicker month={month} onMonthChange={onMonthChange} />
                      </div>
                      <ProjectReviewEntries
                        key={month}
                        organizationSlug={organizationSlug}
                        period={{ month, today: period.today }}
                      />
                    </div>
                  ),
                },
                {
                  value: 'coverage',
                  label: t(($) => $.projectCoverage),
                  content: (
                    <ProjectCoveragePanel
                      organizationSlug={organizationSlug}
                      initialDate={workDateInReportingMonth(month, period.today)}
                    />
                  ),
                },
              ]}
            />
          );
        }}
      </QueryContent>
    </PageLayout>
  );
}
