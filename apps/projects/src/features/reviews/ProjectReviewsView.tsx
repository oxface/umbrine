import { useTranslation } from '@umbrine/i18n';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useState, type ComponentProps } from 'react';
import {
  ProjectReviewOverview,
  ReportingMonthPicker,
  reportingMonthFor,
  useReportingMonth,
  workDateInReportingMonth,
  type ProjectReviewSelection,
} from '@umbrine/time-reporting-work';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { ProjectCoveragePanel } from './ProjectCoveragePanel';
import { ProjectReviewEntries } from './ProjectReviewEntries';
import { ProjectOvertimeApprovals } from './ProjectOvertimeApprovals';
import { isProjectReviewTab, type ProjectReviewLocation } from './project-review-location';

export function ProjectReviewsView({
  organizationSlug,
  location,
  onLocationChange,
}: {
  organizationSlug: string;
  location: ProjectReviewLocation;
  onLocationChange: (change: ProjectReviewLocation) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const reviewAccess = useReportingMonth(organizationSlug);
  const [openedProject, setOpenedProject] = useState<ProjectReviewSelection>();

  function openProject(selection: ProjectReviewSelection) {
    setOpenedProject(selection);
    onLocationChange({
      tab: 'entries',
      month: reportingMonthFor(selection.date),
      project: selection.projectId,
      week: selection.period === 'Week' ? selection.date : undefined,
    });
  }

  return (
    <PageLayout>
      <div className="flex items-center gap-2">
        <h1 className="m-0">{t(($) => $.reviews)}</h1>
        <ContextHelp article="time-reporting/review" label={t(($) => $.reviews)} />
      </div>
      <QueryContent state={reviewAccess} loading={t(($) => $.reviewersLoading)}>
        {(period) => {
          if (!period.isReviewer && !period.isOvertimeApprover) {
            return (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $.reviewAccessRequired)}
              </p>
            );
          }

          const month = location.month ?? period.month;
          const overviewDate = location.week ?? workDateInReportingMonth(month, period.today);
          const initialProject = location.project
            ? {
                id: location.project,
                name:
                  openedProject?.projectId === location.project
                    ? openedProject.projectName
                    : t(($) => $.projectReviewSelectedProject),
              }
            : undefined;
          const sections: ComponentProps<typeof RecordTabs>['items'] = period.isReviewer
            ? [
                {
                  value: 'overview',
                  label: t(($) => $.projectReviewOverview),
                  content: (
                    <ProjectReviewOverview
                      key={overviewDate}
                      organizationSlug={organizationSlug}
                      scope="reviewer"
                      initialDate={overviewDate}
                      initialPeriod={location.week ? 'Week' : 'Month'}
                      onOpenProject={openProject}
                    />
                  ),
                },
                {
                  value: 'entries',
                  label: t(($) => $.reviewEntriesTab),
                  content: (
                    <div className="grid gap-4">
                      <div>
                        <ReportingMonthPicker
                          month={month}
                          onMonthChange={(next) =>
                            onLocationChange({ month: next, week: undefined })
                          }
                        />
                      </div>
                      <ProjectReviewEntries
                        key={`${month}:${location.project ?? ''}:${location.week ?? ''}`}
                        organizationSlug={organizationSlug}
                        period={{ month, today: period.today }}
                        reviewerPersonId={period.personId}
                        initialProject={initialProject}
                        initialWeekDate={location.week}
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
              ]
            : [];
          if (period.isOvertimeApprover) {
            sections.push({
              value: 'overtime',
              label: t(($) => $.overtimeApprovals),
              content: (
                <div className="grid gap-4">
                  <div>
                    <ReportingMonthPicker
                      month={month}
                      onMonthChange={(next) => onLocationChange({ month: next, week: undefined })}
                    />
                  </div>
                  <ProjectOvertimeApprovals
                    key={month}
                    organizationSlug={organizationSlug}
                    month={month}
                  />
                </div>
              ),
            });
          }

          return (
            <RecordTabs
              label={t(($) => $.reviews)}
              items={sections}
              value={location.tab ?? sections[0]?.value}
              onValueChange={(value) => {
                if (isProjectReviewTab(value)) onLocationChange({ tab: value });
              }}
            />
          );
        }}
      </QueryContent>
    </PageLayout>
  );
}
