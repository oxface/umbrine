import { useTranslation } from '@umbrine/i18n';
import { Input } from '@umbrine/ui/components/input';
import type { ExpertCriteria } from './api';

export type CriteriaDraft = {
  technologies: string;
  deploymentContext: string;
  preferredProvider: string;
};

export function expertCriteria(draft: CriteriaDraft): ExpertCriteria {
  return {
    technologies: draft.technologies
      .split(',')
      .map((term) => term.trim())
      .filter(Boolean),
    deploymentContext: draft.deploymentContext.trim() || null,
    preferredProvider: draft.preferredProvider.trim() || null,
  };
}

export function ExpertCriteriaFields({
  criteria,
  onChange,
  disabled,
}: {
  criteria: CriteriaDraft;
  onChange: (criteria: CriteriaDraft) => void;
  disabled: boolean;
}) {
  const { t } = useTranslation('projects');
  return (
    <div className="grid gap-3 sm:grid-cols-2">
      <label className="grid gap-2 text-sm font-medium sm:col-span-2">
        {t(($) => $.expertTechnologies)}
        <Input
          value={criteria.technologies}
          disabled={disabled}
          maxLength={650}
          onChange={(event) => onChange({ ...criteria, technologies: event.currentTarget.value })}
        />
      </label>
      <label className="grid gap-2 text-sm font-medium">
        {t(($) => $.expertDeploymentContext)}
        <Input
          value={criteria.deploymentContext}
          disabled={disabled}
          maxLength={80}
          onChange={(event) =>
            onChange({ ...criteria, deploymentContext: event.currentTarget.value })
          }
        />
      </label>
      <label className="grid gap-2 text-sm font-medium">
        {t(($) => $.expertProvider)}
        <Input
          value={criteria.preferredProvider}
          disabled={disabled}
          maxLength={80}
          onChange={(event) =>
            onChange({ ...criteria, preferredProvider: event.currentTarget.value })
          }
        />
      </label>
    </div>
  );
}
