import { useQueryClient } from '@tanstack/react-query';
import { client, parameters } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { BaselineImportPanel } from '@umbrine/ui/components/baseline-import-panel';

const template = 'person_source_key_v1,display_name,contact_email\r\n';

export function PeopleImportPanel({
  organizationSlug,
  onClose,
}: {
  organizationSlug: string;
  onClose: () => void;
}) {
  const { t } = useTranslation('personnel');
  const { user } = useAccount();
  const cache = useQueryClient();
  const params = parameters(organizationSlug);

  return (
    <BaselineImportPanel
      title={t(($) => $['peopleView.importCsv'])}
      description={t(($) => $['peopleView.importDescription'])}
      templateName="umbrine-people-v1.csv"
      template={template}
      previewCsv={(csv) =>
        client.POST(
          '/api/organizations/{organizationSlug}/personnel/people/baseline-import/preview',
          {
            params,
            body: { csv },
          },
        )
      }
      applyCsv={async (csv, revision) => {
        const result = await client.POST(
          '/api/organizations/{organizationSlug}/personnel/people/baseline-import/apply',
          { params, body: { csv, revision } },
        );
        await cache.invalidateQueries({ queryKey: ['people', user.id, organizationSlug] });
        return result;
      }}
      onClose={onClose}
    />
  );
}
