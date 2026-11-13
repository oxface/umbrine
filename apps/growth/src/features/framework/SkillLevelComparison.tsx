import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { SkillContent } from './api';

export function SkillLevelComparison({ levels }: { levels: SkillContent['levels'] }) {
  const { t } = useTranslation('growth');
  return (
    <div className="grid min-w-0 gap-4 lg:grid-cols-2">
      {levels.map((level, index) => (
        <section
          key={level.key}
          className="min-w-0 space-y-3 rounded-xl border border-border bg-card p-4"
        >
          <h4 className="m-0 font-semibold">
            {index + 1}. {level.label}
          </h4>
          <p className="whitespace-pre-wrap wrap-break-word text-sm">{level.description}</p>
          {index > 0 && (
            <Badge variant="outline">
              {t(($) => $[level.includesLowerLevels ? 'cumulative' : 'independentLevel'])}
            </Badge>
          )}
          {level.lowerLevelExceptions && (
            <p className="whitespace-pre-wrap text-sm">{level.lowerLevelExceptions}</p>
          )}
          <ul className="m-0 space-y-3 pl-5 text-sm">
            {level.points.map((point) => (
              <li key={point.key} className="whitespace-pre-wrap wrap-break-word">
                <span>{point.description}</span>
                {point.requiredXp !== null && (
                  <span className="mt-1 block text-xs text-muted-foreground">
                    {t(($) => $.xpValue, { value: point.requiredXp })}
                  </span>
                )}
              </li>
            ))}
          </ul>
        </section>
      ))}
    </div>
  );
}
