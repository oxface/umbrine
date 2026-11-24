import { useTranslation } from '@umbrine/i18n';
import { ProjectReviewOverview } from '@umbrine/time-reporting-work';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { AbsenceReconciliationPanel } from './AbsenceReconciliationPanel';
import { ReportingCoveragePanel } from './ReportingCoveragePanel';
import { ReviewOversightPanel } from './ReviewOversightPanel';

export function ReportingCoverageWorkspace({
  organizationSlug,
  canClose,
  canApproveAbsence,
}: {
  organizationSlug: string;
  canClose: boolean;
  canApproveAbsence: boolean;
}) {
  const { t } = useTranslation('timeReporting');

  return (
    <RecordTabs
      label={t(($) => $.coverage)}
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
            <ReportingCoveragePanel organizationSlug={organizationSlug} canClose={canClose} />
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
