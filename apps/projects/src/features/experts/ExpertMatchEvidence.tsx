import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { ExpertCandidate } from './api';

export function ExpertMatchEvidence({ candidate }: { candidate: ExpertCandidate }) {
  const { t } = useTranslation('projects');
  const locale = useLocale();
  const experience = candidate.experience;
  const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const number = new Intl.NumberFormat(locale);
  if (!experience && candidate.matches.length === 0) {
    return <span className="text-muted-foreground">{t(($) => $.matchedByName)}</span>;
  }

  return (
    <div className="grid gap-2 whitespace-normal wrap-break-word">
      {experience && (
        <div className="grid gap-1">
          <div className="flex flex-wrap gap-1.5">
            <Badge variant={experience.meetsRequirements ? 'default' : 'secondary'}>
              {experience.meetsRequirements
                ? t(($) => $.expertFullMatch)
                : t(($) => $.expertPartialMatch)}
            </Badge>
            <Badge variant="outline">{t(($) => $.expertSelfReported)}</Badge>
          </div>
          <div className="font-medium">
            {[experience.technologies.join(', '), experience.deploymentContext, experience.provider]
              .filter(Boolean)
              .join(' · ')}
          </div>
          <div>{experience.activity}</div>
          <div className="text-muted-foreground">
            {t(($) => $.expertLastUsed, { date: date.format(new Date(experience.lastUsedOn)) })}
          </div>
        </div>
      )}
      {candidate.matches.length > 0 && (
        <ul className="m-0 grid list-none gap-1 p-0">
          {candidate.matches.map((match, index) => (
            <li key={`${match.skillName}:${index}`}>
              <span className="font-medium">{match.skillName}</span>
              <span className="block text-muted-foreground">
                {[
                  t(($) => $.expertReviewed),
                  match.confirmedLevel,
                  match.confirmedActiveMonths == null
                    ? null
                    : t(($) => $.confirmedMonths, {
                        months: number.format(Number(match.confirmedActiveMonths)),
                      }),
                ]
                  .filter(Boolean)
                  .join(' · ')}
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
