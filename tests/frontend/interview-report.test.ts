import assert from 'node:assert/strict';
import test from 'node:test';
import { reportConcerns } from '../../apps/hiring/src/features/interviews/reports/report-assessment.ts';

const criteria = [
  {
    slug: 'backend',
    revision: 1,
    targetLevelKey: 'good',
    assessmentNotes: 'Production .NET required',
    content: {
      name: 'Backend',
      description: '',
      levels: [
        { key: 'none', label: 'None', description: '' },
        { key: 'good', label: 'Good', description: '' },
      ],
    },
  },
];
const finding = {
  criterionSlug: 'backend',
  levelKey: null as string | null,
  evidence: '',
  comment: '',
  sourceKeys: [] as string[],
  requirementGap: null as string | null,
};

void test('report concerns distinguish unknown coverage from an actual below-target level', () => {
  const unknown = reportConcerns({ summary: '', findings: [finding] }, criteria)[0]!;
  assert.equal(unknown.unassessed, true);
  assert.equal(unknown.belowTarget, false);
  const below = reportConcerns(
    { summary: '', findings: [{ ...finding, levelKey: 'none' }] },
    criteria,
  )[0]!;
  assert.equal(below.unassessed, false);
  assert.equal(below.belowTarget, true);
});

void test('explicit requirement gaps remain visible even with a met rubric target', () => {
  const concerns = reportConcerns(
    {
      summary: 'Overall impression is positive',
      findings: [
        {
          ...finding,
          levelKey: 'good',
          requirementGap: 'The candidate reports no production .NET experience.',
        },
      ],
    },
    criteria,
  );
  assert.equal(concerns.length, 1);
  assert.equal(concerns[0]!.belowTarget, false);
  assert.match(concerns[0]!.requirementGap, /production/);
  assert.equal(
    reportConcerns({ summary: '', findings: [{ ...finding, levelKey: 'good' }] }, criteria).length,
    0,
  );
});
