import { useTranslation } from '@umbrine/i18n';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { ReportingCoveragePanel } from './ReportingCoveragePanel';
import { ReviewOversightPanel } from './ReviewOversightPanel';

export function ReportingCoverageWorkspace({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('timeReporting');

  return (
    <RecordTabs
      label={t(($) => $.coverage)}
      items={[
        {
          value: 'people',
          label: t(($) => $.peopleCoverageTab),
          content: <ReportingCoveragePanel organizationSlug={organizationSlug} />,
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
