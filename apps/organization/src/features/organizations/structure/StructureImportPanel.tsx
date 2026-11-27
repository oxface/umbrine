import { useQueryClient } from '@tanstack/react-query';
import { client, parameters } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { BaselineImportPanel } from '@umbrine/ui/components/baseline-import-panel';

const template = 'structure_source_key_v1,kind,name,parent_source_key\r\n';

export function StructureImportPanel({
  organizationSlug,
  onClose,
}: {
  organizationSlug: string;
  onClose: () => void;
}) {
  const { t } = useTranslation('organization');
  const { user } = useAccount();
  const cache = useQueryClient();
  const params = parameters(organizationSlug);

  return (
    <BaselineImportPanel
      title={t(($) => $['structure.importCsv'])}
      description={t(($) => $['structure.importDescription'])}
      templateName="umbrine-structure-v1.csv"
      template={template}
      previewCsv={(csv) =>
        client.POST('/api/organizations/{organizationSlug}/structure/baseline-import/preview', {
          params,
          body: { csv },
        })
      }
      applyCsv={async (csv, revision) => {
        const result = await client.POST(
          '/api/organizations/{organizationSlug}/structure/baseline-import/apply',
          { params, body: { csv, revision } },
        );
        await Promise.all([
          cache.invalidateQueries({
            queryKey: ['organization-structure', user.id, organizationSlug],
          }),
          cache.invalidateQueries({ queryKey: ['history', user.id, organizationSlug] }),
        ]);
        return result;
      }}
      onClose={onClose}
    />
  );
}
