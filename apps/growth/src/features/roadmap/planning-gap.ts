type Level = { key: string; includesLowerLevels: boolean; lowerLevelExceptions: string };

export type PlanningGap =
  { kind: 'missing' | 'revision' | 'unknown' | 'meets' } | { kind: 'below'; distance: number };

// Ordered levels describe a planning scale, not evidence of accepted rubric points.
export function planningGap(
  target: { revision: number | string; levelKey: string },
  baseline: { revision: number | string; levelKey: string } | undefined,
  levels: Level[],
): PlanningGap {
  if (!baseline) return { kind: 'missing' };
  if (Number(target.revision) !== Number(baseline.revision)) return { kind: 'revision' };
  const required = levels.findIndex((level) => level.key === target.levelKey);
  const current = levels.findIndex((level) => level.key === baseline.levelKey);
  if (required < 0 || current < 0) return { kind: 'unknown' };
  if (current < required) return { kind: 'below', distance: required - current };
  if (current === required) return { kind: 'meets' };
  const higher = levels[current];
  return inheritsLowerLevels(higher) ? { kind: 'meets' } : { kind: 'unknown' };
}
import { inheritsLowerLevels } from '../framework/skill-requirements.ts';
