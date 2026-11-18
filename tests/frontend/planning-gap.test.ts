import { test } from 'node:test';
import assert from 'node:assert/strict';
import { requirementLevels } from '../../apps/growth/src/features/framework/skill-requirements.ts';
import { planningGap } from '../../apps/growth/src/features/roadmap/planning-gap.ts';
const levels = [
  { key: 'basic', includesLowerLevels: false, lowerLevelExceptions: '' },
  { key: 'strong', includesLowerLevels: true, lowerLevelExceptions: '' },
  { key: 'expert', includesLowerLevels: true, lowerLevelExceptions: '' },
];
void test('planning gaps retain missing baselines and incompatible rubrics as unknown', () => {
  const target = { revision: 2, levelKey: 'strong' };
  assert.deepEqual(planningGap(target, undefined, levels), { kind: 'missing' });
  assert.deepEqual(planningGap(target, { revision: 1, levelKey: 'expert' }, levels), {
    kind: 'revision',
  });
  assert.deepEqual(planningGap(target, { revision: 2, levelKey: 'removed' }, levels), {
    kind: 'unknown',
  });
});
void test('higher baseline ratings only meet a target when lower expectations are included without exceptions', () => {
  const target = { revision: 1, levelKey: 'basic' };
  const baseline = { revision: 1, levelKey: 'expert' };
  assert.deepEqual(planningGap(target, baseline, levels), { kind: 'meets' });
  assert.deepEqual(
    planningGap(
      target,
      baseline,
      levels.map((level) => ({ ...level, includesLowerLevels: false })),
    ),
    { kind: 'unknown' },
  );
  assert.deepEqual(
    planningGap(
      target,
      baseline,
      levels.map((level) => ({ ...level, lowerLevelExceptions: 'Some requirements excluded' })),
    ),
    { kind: 'unknown' },
  );
  assert.deepEqual(planningGap(baseline, target, levels), { kind: 'below', distance: 2 });
});

void test('XP requirements include inherited levels while written exceptions and point links exclude lower thresholds', () => {
  const rubric = [
    { ...levels[0]!, points: [{ key: 'practice', requiredXp: 9 }] },
    { ...levels[1]!, points: [{ key: 'practice', requiredXp: 1 }] },
  ];
  assert.deepEqual(
    requirementLevels(rubric, 'strong').flatMap((level) => level.points),
    [
      { key: 'practice', requiredXp: 9 },
      { key: 'practice', requiredXp: 1 },
    ],
  );
  const excepted = rubric.map((level) => ({
    ...level,
    lowerLevelExceptions: 'Assess basic expectations separately',
  }));
  assert.deepEqual(
    requirementLevels(excepted, 'strong').flatMap((level) => level.points),
    [{ key: 'practice', requiredXp: 1 }],
  );
  assert.deepEqual(
    requirementLevels(rubric, 'strong', 'practice').flatMap((level) => level.points),
    [{ key: 'practice', requiredXp: 1 }],
  );
});
