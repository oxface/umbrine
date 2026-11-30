import { ContextHelp } from '@umbrine/app-shell/help';
import { useQueryClient } from '@tanstack/react-query';
import { client, parameters } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { BaselineImportPanel } from '@umbrine/ui/components/baseline-import-panel';

export type RelationshipDataset = 'employment' | 'affiliations' | 'managers';

const datasets = {
  employment: {
    title: 'peopleView.importEmployment',
    description: 'peopleView.importEmploymentDescription',
    template: 'person_source_key_v1,starts_on,verification_source\r\n',
    preview:
      '/api/organizations/{organizationSlug}/personnel/people/baseline-import/employment/preview',
    apply:
      '/api/organizations/{organizationSlug}/personnel/people/baseline-import/employment/apply',
    query: 'person-employment',
  },
  affiliations: {
    title: 'peopleView.importAffiliations',
    description: 'peopleView.importAffiliationsDescription',
    template:
      'affiliation_source_key_v1,person_source_key,structure_source_key,starts_on,ends_on\r\n',
    preview:
      '/api/organizations/{organizationSlug}/personnel/people/baseline-import/affiliations/preview',
    apply:
      '/api/organizations/{organizationSlug}/personnel/people/baseline-import/affiliations/apply',
    query: 'person-affiliations',
  },
  managers: {
    title: 'peopleView.importManagers',
    description: 'peopleView.importManagersDescription',
    template:
      'manager_assignment_source_key_v1,person_source_key,manager_source_key,starts_on,ends_on\r\n',
    preview:
      '/api/organizations/{organizationSlug}/personnel/people/baseline-import/managers/preview',
    apply: '/api/organizations/{organizationSlug}/personnel/people/baseline-import/managers/apply',
    query: 'person-reporting-lines',
  },
} as const;

export function RelationshipImportPanel({
  organizationSlug,
  dataset,
  onClose,
}: {
  organizationSlug: string;
  dataset: RelationshipDataset;
  onClose: () => void;
}) {
  const { t } = useTranslation('personnel');
  const { user } = useAccount();
  const cache = useQueryClient();
  const params = parameters(organizationSlug);
  const { title, description, template, preview, apply, query } = datasets[dataset];
  const panelTitle = t(($) => $[title]);

  return (
    <BaselineImportPanel
      title={panelTitle}
      help={
        dataset === 'employment' ? (
          <ContextHelp article="personnel/people" section="employment-import" label={panelTitle} />
        ) : undefined
      }
      description={t(($) => $[description])}
      templateName={`umbrine-${dataset}-v1.csv`}
      template={template}
      previewCsv={(csv) => client.POST(preview, { params, body: { csv } })}
      applyCsv={async (csv, revision) => {
        const result = await client.POST(apply, { params, body: { csv, revision } });
        await Promise.all([
          cache.invalidateQueries({ queryKey: [query, user.id, organizationSlug] }),
          cache.invalidateQueries({ queryKey: ['person-history', user.id, organizationSlug] }),
        ]);
        return result;
      }}
      onClose={onClose}
    />
  );
}
