import { useState, type ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import type { components } from '@umbrine/api-client/schema';
import type { Requirement } from './api';
import { requirementLevels } from './skill-requirements';

export function SkillDefinitionReference({
  requirement,
  source,
  loading,
  error,
  compact = false,
  defaultOpen = false,
  context,
}: {
  requirement: Requirement;
  source?: components['schemas']['SkillRevision']['content'];
  loading: boolean;
  error: Error | null;
  compact?: boolean;
  defaultOpen?: boolean;
  context?: ReactNode;
}) {
  const { t } = useTranslation('roadmap');
  const [open, setOpen] = useState(defaultOpen);
  const level = source?.levels.find((item) => item.key === requirement.levelKey);
  const point = level?.points.find((item) => item.key === requirement.pointKey);
  const lower = source
    ? requirementLevels(source.levels, requirement.levelKey, requirement.pointKey).filter(
        (item) => item.key !== requirement.levelKey,
      )
    : [];
  const label = loading
    ? t(($) => $.loading)
    : source &&
      level &&
      (point
        ? t(($) => $.pointReference, {
            skill: source.name,
            revision: requirement.revision,
            level: level.label,
            point: point.description,
          })
        : t(($) => $.reference, {
            skill: source.name,
            revision: requirement.revision,
            level: level.label,
          }));
  if (compact)
    return (
      <>
        <ErrorMessage error={error} />
        <span className="wrap-break-word font-medium">{label}</span>
      </>
    );
  return (
    <details
      open={open}
      onToggle={(event) => setOpen(event.currentTarget.open)}
      className="min-w-0 rounded-lg border border-border p-3"
    >
      <summary className="cursor-pointer wrap-break-word text-sm font-medium">{label}</summary>
      <ErrorMessage error={error} />
      {open && level && (
        <div className="mt-3 space-y-3 whitespace-pre-wrap wrap-break-word text-sm">
          {context}
          {point ? (
            <div className="space-y-2">
              <p>{point.description}</p>
              {point.requiredXp !== null && (
                <p>{t(($) => $.experience, { value: String(point.requiredXp) })}</p>
              )}
            </div>
          ) : (
            <>
              {[...lower, level].map((item) => (
                <div key={item.key} className="space-y-2">
                  <h4 className="text-sm font-medium">{item.label}</h4>
                  <p>{item.description}</p>
                  {item.points.map((p) => (
                    <div key={p.key} className="space-y-2">
                      <p>{p.description}</p>
                      {p.requiredXp !== null && (
                        <p>{t(($) => $.experience, { value: String(p.requiredXp) })}</p>
                      )}
                    </div>
                  ))}
                </div>
              ))}
              {level.lowerLevelExceptions && <p>{level.lowerLevelExceptions}</p>}
            </>
          )}
        </div>
      )}
    </details>
  );
}
