import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ReportingSettingsForm } from './ReportingSettingsForm';
import { useReportingSettings } from './useReportingSettings';

export function ReportingSettingsPanel({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('timeReporting');
  const { workspace, save, reload } = useReportingSettings(organizationSlug);

  return (
    <QueryContent state={workspace} loading={t(($) => $.settingsLoading)}>
      {(data) => (
        <ReportingSettingsForm
          organizationSlug={organizationSlug}
          workspace={data}
          save={save}
          reload={reload}
        />
      )}
    </QueryContent>
  );
}
