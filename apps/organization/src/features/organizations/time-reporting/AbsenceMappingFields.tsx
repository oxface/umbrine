import { useTranslation } from '@umbrine/i18n';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import type { ReportingSettings, ReportingSettingsWorkspace } from './api';

export const absenceCategories = [
  { id: 1, label: 'paidLeave' },
  { id: 2, label: 'unpaidLeave' },
  { id: 3, label: 'sickness' },
] as const;

export type Mapping = NonNullable<ReportingSettings['mappings']>[number];

export function AbsenceMappingFields({
  mapping,
  label,
  projects,
  disabled,
  onChange,
}: {
  mapping: Mapping;
  label: string;
  projects: ReportingSettingsWorkspace['internalProjects'];
  disabled: boolean;
  onChange: (mapping: Mapping) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const project = projects.find((candidate) => candidate.id === mapping.projectId);
  const options = projects
    .filter((candidate) => candidate.articles.length > 0)
    .map((candidate) => ({ value: candidate.id, label: candidate.name }));

  return (
    <fieldset className="grid min-w-0 gap-3 rounded-lg border border-border px-3 pb-3 sm:grid-cols-2">
      <legend className="px-1 text-sm font-medium">{label}</legend>
      <FieldSelect
        label={t(($) => $.absenceProject, { category: label })}
        value={mapping.projectId}
        options={[{ value: '', label: t(($) => $.unmapped) }, ...options]}
        disabled={disabled}
        onChange={(projectId) => onChange({ ...mapping, projectId, articleId: '' })}
      />
      <FieldSelect
        label={t(($) => $.absenceArticle, { category: label })}
        value={mapping.articleId}
        options={(project?.articles ?? []).map((article) => ({
          value: article.id,
          label: article.name,
        }))}
        disabled={disabled || !project}
        onChange={(articleId) => onChange({ ...mapping, articleId })}
      />
    </fieldset>
  );
}
