import assert from 'node:assert/strict';
import test from 'node:test';
import { preparationMaterialSettings } from '../../apps/hiring/src/features/interview-content/batches/preparation-material-settings.ts';
type InterviewPreparation = Parameters<typeof preparationMaterialSettings>[0];

const record = {
  considerationSlug: 'case-private',
  // Untrusted/private additions cannot flow to shared material authoring.
  context: { cvText: 'PRIVATE CV', screeningNotes: 'PRIVATE SCREENING' },
  sections: [{ selection: { deliveryNotes: 'PRIVATE DELIVERY' } }],
  blueprint: {
    content: {
      sections: [
        {
          key: 'tech',
          title: 'Technical conversation',
          objective: 'Explore API design',
          minutes: 25,
          criterionSlugs: ['backend', 'testing'],
        },
      ],
    },
  },
  pool: {
    coverage: [{ criterionSlug: 'backend', revision: 2, name: 'Backend', targetLevel: 'Strong' }],
    members: [
      {
        isActive: true,
        expertise: {
          criteria: [
            {
              qualification: { criterionSlug: 'backend', technologyContext: '.NET' },
              needsReview: false,
            },
          ],
        },
      },
      {
        isActive: false,
        expertise: {
          criteria: [
            {
              qualification: { criterionSlug: 'backend', technologyContext: 'INACTIVE CONTEXT' },
              needsReview: false,
            },
          ],
        },
      },
      {
        isActive: true,
        expertise: {
          criteria: [
            {
              qualification: { criterionSlug: 'backend', technologyContext: 'STALE CONTEXT' },
              needsReview: true,
            },
          ],
        },
      },
    ],
  },
} as unknown as InterviewPreparation;

void test('material handoff pins exact revision and shares section budget without copying candidate-private inputs', () => {
  const result = preparationMaterialSettings(record, 'tech', 'backend')!;
  assert.equal(result.revision, '2');
  assert.equal(result.technologyContext, '.NET');
  assert.match(result.notes, /25 minutes shared across 2 criteria/);
  assert.match(result.notes, /Strong/);
  assert.doesNotMatch(JSON.stringify(result), /PRIVATE|INACTIVE|STALE/);
});
void test('material handoff refuses unrelated or removed criterion and section references', () => {
  assert.equal(preparationMaterialSettings(record, 'intro', 'backend'), undefined);
  assert.equal(preparationMaterialSettings(record, 'tech', 'cloud'), undefined);
});
