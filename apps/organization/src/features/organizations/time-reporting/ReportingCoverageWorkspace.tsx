import { useTranslation } from '@umbrine/i18n';
import { ProjectReviewOverview } from '@umbrine/time-reporting-work';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { ReportingCoveragePanel } from './ReportingCoveragePanel';
import { ReviewOversightPanel } from './ReviewOversightPanel';

export function ReportingCoverageWorkspace({
  organizationSlug,
  canClose,
}: {
  organizationSlug: string;
  canClose: boolean;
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
          value: 'reviews',
          label: t(($) => $.reviewOversight),
          content: <ReviewOversightPanel organizationSlug={organizationSlug} />,
        },
      ]}
    />
  );
}
