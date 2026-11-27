import { useTranslation } from '@umbrine/i18n';
import { ProjectReviewOverview } from '@umbrine/time-reporting-work';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { AbsenceReconciliationPanel } from './AbsenceReconciliationPanel';
import { ReportingCoveragePanel, type PeopleCoverageLocation } from './ReportingCoveragePanel';
import { ReviewOversightPanel } from './ReviewOversightPanel';

export function ReportingCoverageWorkspace({
  organizationSlug,
  canClose,
  peopleCoverage,
  showAbsenceAdjustments,
  canApproveAbsence,
}: {
  organizationSlug: string;
  canClose: boolean;
  peopleCoverage?: PeopleCoverageLocation;
  showAbsenceAdjustments?: boolean;
  canApproveAbsence: boolean;
}) {
  const { t } = useTranslation('timeReporting');

  return (
    <RecordTabs
      label={t(($) => $.coverage)}
      defaultValue={
        peopleCoverage ? 'people' : showAbsenceAdjustments ? 'absence-adjustments' : undefined
      }
      items={[
        {
          value: 'projects',
          label: t(($) => $.projectReviewOverview),
          content: (
            <ProjectReviewOverview organizationSlug={organizationSlug} scope="organization" />
          ),
        },
        {
          value: 'people',
          label: t(($) => $.peopleCoverageTab),
          content: (
            <ReportingCoveragePanel
              organizationSlug={organizationSlug}
              canClose={canClose}
              initial={peopleCoverage}
            />
          ),
        },
        {
          value: 'absence-adjustments',
          label: t(($) => $.absenceAdjustments),
          content: (
            <AbsenceReconciliationPanel
              organizationSlug={organizationSlug}
              canApprove={canApproveAbsence}
            />
          ),
        },
        {
          value: 'reviews',
          label: t(($) => $.reviewOversight),
          content: <ReviewOversightPanel organizationSlug={organizationSlug} />,
        },
      ]}
    />
  );
}
