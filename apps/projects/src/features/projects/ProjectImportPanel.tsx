import { useQueryClient } from '@tanstack/react-query';
import { client, parameters } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { BaselineImportPanel } from '@umbrine/ui/components/baseline-import-panel';
import { catalogueKey } from './useProjectCatalogue';

const datasets = {
  CustomerAccounts: {
    title: 'importCustomerAccounts',
    description: 'importCustomerAccountsDescription',
    templateName: 'customer-accounts',
    template: 'customer_account_source_key_v1,name\r\n',
  },
  Projects: {
    title: 'importProjects',
    description: 'importProjectsDescription',
    templateName: 'projects',
    template: 'project_source_key_v1,name,customer_account_source_key\r\n',
  },
  Assignments: {
    title: 'importAssignments',
    description: 'importAssignmentsDescription',
    templateName: 'project-assignments',
    template:
      'project_assignment_source_key_v1,project_source_key,person_source_key,responsibility,starts_on,ends_on\r\n',
  },
} as const;

export type ProjectImportDataset = keyof typeof datasets;

export function ProjectImportPanel({
  organizationSlug,
  dataset,
  onClose,
}: {
  organizationSlug: string;
  dataset: ProjectImportDataset;
  onClose: () => void;
}) {
  const { t } = useTranslation('projects');
  const { user } = useAccount();
  const cache = useQueryClient();
  const params = { path: { ...parameters(organizationSlug).path, dataset } };
  const { title, description, templateName, template } = datasets[dataset];

  return (
    <BaselineImportPanel
      title={t(($) => $[title])}
      description={t(($) => $[description])}
      templateName={`umbrine-${templateName}-v1.csv`}
      template={template}
      previewCsv={(csv) =>
        client.POST(
          '/api/organizations/{organizationSlug}/projects/baseline-import/{dataset}/preview',
          {
            params,
            body: { csv },
          },
        )
      }
      applyCsv={async (csv, revision) => {
        const result = await client.POST(
          '/api/organizations/{organizationSlug}/projects/baseline-import/{dataset}/apply',
          { params, body: { csv, revision } },
        );
        await cache.invalidateQueries({
          queryKey:
            dataset === 'Assignments'
              ? ['project-assignments', user.id, organizationSlug]
              : catalogueKey(user.id, organizationSlug),
        });
        return result;
      }}
      onClose={onClose}
    />
  );
}
