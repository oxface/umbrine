import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import type { InterviewPreparation } from './api';

export function PreparationMaterialLinks({
  organizationSlug,
  record,
  sectionKey,
}: {
  organizationSlug: string;
  record: InterviewPreparation;
  sectionKey: string;
}) {
  const { t } = useTranslation('hiring');
  const permissions = useHiringPermissions(organizationSlug);
  const section = record.blueprint.content.sections.find((x) => x.key === sectionKey);
  if (!permissions.canViewContent || !section?.criterionSlugs.length) return null;
  return (
    <div className="grid gap-2">
      <p className="m-0 text-xs text-muted-foreground">{t(($) => $['materialHandoff.help'])}</p>
      {record.pool.coverage
        .filter((x) => section.criterionSlugs.includes(x.criterionSlug))
        .map((criterion) => (
          <Link
            key={criterion.criterionSlug}
            className="text-sm underline"
            to="/organizations/$organizationSlug/interview-content/criteria/$criterionSlug"
            params={{ organizationSlug, criterionSlug: criterion.criterionSlug }}
            search={{ fromCase: record.considerationSlug, sectionKey }}
          >
            {t(($) => $['materialHandoff.prepare'])}: {criterion.name}
          </Link>
        ))}
    </div>
  );
}
