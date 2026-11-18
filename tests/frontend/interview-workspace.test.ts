import assert from 'node:assert/strict';
import test from 'node:test';
import {
  interviewAgenda,
  newInterviewObservation,
  notesForInterviewFocus,
} from '../../apps/hiring/src/features/interviews/interview-workspace.ts';
import { interviewReferenceFromBrief } from '../../apps/hiring/src/features/interviews/interview-reference.ts';

type Session = Parameters<typeof interviewAgenda>[0];
const session = {
  sections: [
    { key: 'intro', title: 'Introduction', criterionSlugs: [], materials: [] },
    {
      key: 'technical',
      title: 'Technical conversation',
      criterionSlugs: ['backend', 'testing'],
      materials: [
        { slug: 'question', content: { criteria: [{ criterionSlug: 'backend' }] } },
        {
          slug: 'multi',
          content: { criteria: [{ criterionSlug: 'backend' }, { criterionSlug: 'testing' }] },
        },
      ],
    },
    {
      key: 'backup',
      title: 'Backup',
      criterionSlugs: ['backend'],
      materials: [{ slug: 'question', content: { criteria: [{ criterionSlug: 'backend' }] } }],
    },
  ],
} as unknown as Session;

void test('agenda includes free section discussion and keeps repeated material in distinct sections', () => {
  const entries = interviewAgenda(session);
  assert.equal(entries.length, 6);
  assert.equal(new Set(entries.map((entry) => entry.key)).size, 6);
  assert.deepEqual(entries[0]!.focus, { sectionKey: 'intro', materialSlug: null });
  assert.equal(entries[2]!.material?.slug, 'question');
});

void test('typing question notes attaches exact section/material and only an unambiguous criterion', () => {
  assert.deepEqual(
    newInterviewObservation(
      session,
      { sectionKey: 'technical', materialSlug: 'question' },
      'Observed recovery reasoning',
      'note-1',
    ),
    {
      id: 'note-1',
      sectionKey: 'technical',
      materialSlug: 'question',
      criterionSlug: 'backend',
      text: 'Observed recovery reasoning',
    },
  );
  assert.equal(
    newInterviewObservation(
      session,
      { sectionKey: 'technical', materialSlug: 'multi' },
      'Cross-cutting evidence',
      'note-2',
    ).criterionSlug,
    null,
  );
  assert.equal(
    newInterviewObservation(
      session,
      { sectionKey: 'technical', materialSlug: null },
      'Section discussion',
      'note-3',
    ).materialSlug,
    null,
  );
});

void test('navigation groups notes without merging entries or leaking another section with the same question', () => {
  const focus = { sectionKey: 'technical', materialSlug: 'question' };
  const notes = [
    newInterviewObservation(session, focus, 'First observation', '1'),
    newInterviewObservation(session, focus, 'Second observation', '2'),
    newInterviewObservation(
      session,
      { sectionKey: 'backup', materialSlug: 'question' },
      'Backup observation',
      '3',
    ),
    newInterviewObservation(session, null, 'Unstructured observation', '4'),
  ];
  assert.deepEqual(
    notesForInterviewFocus(notes, focus).map((note) => note.id),
    ['1', '2'],
  );
  assert.deepEqual(
    notesForInterviewFocus(notes, null).map((note) => note.id),
    ['4'],
  );
  assert.equal(notes.length, 4);
});

void test('candidate reference copies only selected saved brief fields and preserves reported-evidence wording', () => {
  const brief = {
    content: {
      summary: 'Candidate reports developing APIs.',
      findings: [
        {
          criterionSlug: 'backend',
          evidence: 'Claims retry-safe delivery.',
          toVerify: 'Verify transaction boundaries.',
          warnings: [{ message: 'No concrete failure-recovery example supplied.' }],
        },
        { criterionSlug: 'other', evidence: 'UNSELECTED FINDING', toVerify: '', warnings: [] },
      ],
    },
    opening: {
      source: {
        criteria: [{ criterionSlug: 'backend', content: { name: 'Backend engineering' } }],
      },
    },
    context: { cvText: 'PRIVATE RAW CV', screeningNotes: 'PRIVATE SCREENING' },
    messages: ['PRIVATE CHAT'],
  } as unknown as Parameters<typeof interviewReferenceFromBrief>[0];
  const labels = {
    summary: 'Summary',
    evidence: 'Reported evidence',
    verify: 'Verify',
    warnings: 'Warnings',
  };
  const text = interviewReferenceFromBrief(
    brief,
    { summary: true, criterionSlugs: ['backend'] },
    labels,
  );
  assert.match(text, /Candidate reports developing APIs/);
  assert.match(text, /Backend engineering/);
  assert.match(text, /Reported evidence[\s\S]*Claims retry-safe delivery/);
  assert.match(text, /Verify transaction boundaries/);
  assert.match(text, /No concrete failure-recovery example/);
  assert.doesNotMatch(text, /PRIVATE|UNSELECTED/);
  assert.equal(
    interviewReferenceFromBrief(brief, { summary: false, criterionSlugs: [] }, labels),
    '',
  );
});
