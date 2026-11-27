import { useTranslation } from '@umbrine/i18n';
import { ContextHelp } from '@umbrine/app-shell/help';
import {
  ReportingMonthPicker,
  useReportingMonth,
  workDateInReportingMonth,
} from '@umbrine/time-reporting-work';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { MyAssignmentRequests } from './assignment-requests/MyAssignmentRequests';
import { MyTimeEntries } from './MyTimeEntries';
import { MyOvertimeWeek } from './MyOvertimeWeek';

export function TimeReportingView({
  organizationSlug,
  requestedMonth,
  section,
  onSectionChange,
  requestedDay,
  onMonthChange,
}: {
  organizationSlug: string;
  requestedMonth?: string;
  section?: string;
  onSectionChange: (section: string) => void;
  requestedDay?: string;
  onMonthChange: (month: string) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const { t: projects } = useTranslation('projects');
  const reportingMonth = useReportingMonth(organizationSlug, requestedMonth);

  return (
    <PageLayout>
      <div className="flex items-center gap-2">
        <h1 className="m-0">{t(($) => $.title)}</h1>
        <ContextHelp article="time-reporting/record" label={t(($) => $.title)} />
      </div>
      <QueryContent state={reportingMonth} loading={t(($) => $.monthLoading)}>
        {(period) => (
          <>
            <ReportingMonthPicker month={period.month} onMonthChange={onMonthChange} />
            {period.personId ? (
              <RecordTabs
                value={section ?? 'time'}
                onValueChange={onSectionChange}
                label={t(($) => $.title)}
                items={[
                  {
                    value: 'time',
                    label: t(($) => $.myTimeTab),
                    content: (
                      <MyTimeEntries
                        key={period.month}
                        organizationSlug={organizationSlug}
                        period={period}
                        onMonthChange={onMonthChange}
                      />
                    ),
                  },
                  {
                    value: 'assignment-requests',
                    label: projects(($) => $.assignmentRequests),
                    content: (
                      <MyAssignmentRequests
                        organizationSlug={organizationSlug}
                        initialDate={workDateInReportingMonth(period.month, period.today)}
                      />
                    ),
                  },
                  {
                    value: 'overtime',
                    label: t(($) => $.overtime),
                    content: (
                      <MyOvertimeWeek
                        key={requestedDay ?? period.month}
                        organizationSlug={organizationSlug}
                        today={period.today}
                        initialDate={
                          requestedDay ?? workDateInReportingMonth(period.month, period.today)
                        }
                      />
                    ),
                  },
                ]}
              />
            ) : (
              <MyTimeEntries
                key={period.month}
                organizationSlug={organizationSlug}
                period={period}
                onMonthChange={onMonthChange}
              />
            )}
          </>
        )}
      </QueryContent>
    </PageLayout>
  );
}
