type Level = { key: string; includesLowerLevels: boolean; lowerLevelExceptions: string };

export function inheritsLowerLevels(level: Level): boolean {
  return level.includesLowerLevels && !level.lowerLevelExceptions.trim();
}

// Written exceptions need human interpretation; a point link selects only its own level.
export function requirementLevels<T extends Level>(
  levels: T[],
  levelKey: string,
  pointKey?: string | null,
): T[] {
  const index = levels.findIndex((level) => level.key === levelKey);
  const level = levels[index];
  if (!level) return [];
  return pointKey || !inheritsLowerLevels(level) ? [level] : levels.slice(0, index + 1);
}
