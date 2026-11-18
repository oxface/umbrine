import type { components } from '../../packages/api-client/src/generated/api.d.ts';
import assert from 'node:assert/strict';
import test from 'node:test';
import {
  assessmentSummaryText,
  assessmentText,
} from '../../apps/hiring/src/features/interviews/reports/report-export.ts';

const report: components['schemas']['InterviewReportCompletionDetail'] = {
  id: 'completion',
  revision: 2,
  completedAt: '2026-11-10T12:00:00Z',
  authorId: 'author',
  candidateName: 'Synthetic candidate',
  openingName: 'Backend opening',
  overallRating: 'StrongYes',
  content: {
    summary: 'Positive recommendation with a known stack gap.',
    findings: [
      {
        criterionSlug: 'backend',
        levelKey: 'none',
        evidence: 'Observed evidence',
        comment: 'Limited coverage',
        requirementGap: 'Required stack experience is missing.',
        sourceKeys: ['general-notes'],
      },
    ],
  },
  impressionComment: 'PRIVATE IMPRESSION',
  sources: [{ key: 'general-notes', label: 'Source', text: 'PRIVATE RAW TRANSCRIPT' }],
  methods: {
    organizationInstructions: 'PRIVATE ORG METHOD',
    personalInstructions: 'PRIVATE PERSONAL METHOD',
  },
  sourceVersion: 'fingerprint',
  criteria: [
    {
      slug: 'backend',
      revision: 1,
      targetLevelKey: 'good',
      assessmentNotes: '',
      content: {
        name: 'Backend',
        description: '',
        levels: [
          { key: 'none', label: 'None', description: '' },
          { key: 'good', label: 'Good', description: '' },
        ],
      },
    },
  ],
};
const labels = {
  concerns: 'Concerns',
  belowTarget: 'Below target',
  recommendation: 'Recommendation',
  rating: 'Strong Yes',
  summary: 'Summary',
  level: 'Assessed level',
  unassessed: 'Unassessed',
  evidence: 'Evidence',
  comment: 'Comment',
  gap: 'Requirement gap',
  revision: 'Revision 2',
  completed: 'Nov 10',
};

void test('published assessment exports adopted findings and gap warnings without private source fields', () => {
  const text = assessmentText(report, labels);
  assert.match(text, /Strong Yes/);
  assert.match(text, /Backend/);
  assert.match(text, /Assessed level: None/);
  assert.match(text, /Required stack experience is missing/);
  assert.doesNotMatch(text, /PRIVATE|general-notes|fingerprint/);
  const summary = assessmentSummaryText(report, labels);
  assert.match(summary, /Positive recommendation with a known stack gap/);
  assert.doesNotMatch(summary, /Observed evidence|PRIVATE/);
});

void test('published assessment export keeps an unassessed finding distinct from a rubric None level', () => {
  const text = assessmentText(
    {
      ...report,
      content: {
        ...report.content,
        findings: [{ ...report.content.findings[0]!, levelKey: null }],
      },
    },
    labels,
  );
  assert.match(text, /Assessed level: Unassessed/);
  assert.doesNotMatch(text, /Assessed level: None/);
});

void test('published assessment export retains the shared author attribution', () => {
  assert.match(
    assessmentText({ ...report, authorName: 'Published reviewer' }, labels),
    /Published reviewer/,
  );
});
