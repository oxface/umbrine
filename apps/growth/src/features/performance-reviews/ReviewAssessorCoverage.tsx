import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { components } from '@umbrine/api-client/schema';
import type { Preparation } from './api';

export type AssessorCoverage = components['schemas']['ReviewAssessorCoverage'];

export function ReviewAssessorCoverage({
  coverage,
  stages,
}: {
  coverage: AssessorCoverage;
  stages: Preparation['stages'];
}) {
  const { t } = useTranslation('performanceReviews');
  if (!coverage.skills.length) return null;

  const assigned = new Set(
    stages.flatMap((stage) => stage.participants.map((person) => person.userId)),
  );
  const selected = coverage.matches.filter((match) => assigned.has(match.person.userId));
  const skills = coverage.skills.map((skill) => ({
    ...skill,
    assessors: selected
      .filter((match) => match.skillSlugs.includes(skill.skillSlug))
      .map((match) => match.person.name),
  }));
  const covered = skills.filter((row) => row.assessors.length > 0).length;
  return (
    <section
      className="grid gap-3 rounded-lg border border-border p-4"
      aria-label={t(($) => $.assessorCoverage)}
    >
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 className="m-0 text-base font-semibold">{t(($) => $.assessorCoverage)}</h3>
        <Badge variant="outline">
          {t(($) => $.assessorCoverageCount, { covered, total: skills.length })}
        </Badge>
      </div>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $.assessorCoverageHelp)}</p>
      <ul className="m-0 list-none divide-y divide-border p-0">
        {skills.map((skill) => (
          <li
            key={skill.skillSlug}
            className="grid min-w-0 gap-1 py-2 text-sm sm:grid-cols-[1fr_1fr] sm:gap-4"
          >
            <span className="wrap-break-word font-medium">{skill.name}</span>
            <span className="wrap-break-word text-muted-foreground">
              {skill.assessors.length ? skill.assessors.join(', ') : t(($) => $.noDeclaredCoverage)}
            </span>
          </li>
        ))}
      </ul>
    </section>
  );
}
