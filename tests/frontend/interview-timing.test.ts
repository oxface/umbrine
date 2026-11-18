import assert from 'node:assert/strict';
import test from 'node:test';
import {
  interviewElapsed,
  interviewBudgetStatus,
  formatInterviewElapsed,
  shouldFollowInterviewTopic,
} from '../../apps/hiring/src/features/interviews/interview-timing.ts';

void test('timing accumulates topic revisits, sums sections, and excludes paused gaps', () => {
  const timing = {
    status: 2 as const,
    observedAt: '2026-11-10T10:15:00Z',
    slices: [
      {
        sectionKey: 'backend',
        materialSlug: 'q1',
        startedAt: '2026-11-10T10:00:00Z',
        endedAt: '2026-11-10T10:03:00Z',
      },
      {
        sectionKey: 'intro',
        materialSlug: null,
        startedAt: '2026-11-10T10:05:00Z',
        endedAt: '2026-11-10T10:06:00Z',
      },
      {
        sectionKey: 'backend',
        materialSlug: 'q2',
        startedAt: '2026-11-10T10:06:00Z',
        endedAt: '2026-11-10T10:08:00Z',
      },
      {
        sectionKey: 'backend',
        materialSlug: 'q1',
        startedAt: '2026-11-10T10:10:00Z',
        endedAt: null,
      },
    ],
  };
  const now = Date.parse(timing.observedAt);
  assert.equal(interviewElapsed(timing, now), 11 * 60000);
  assert.equal(
    interviewElapsed(timing, now, { sectionKey: 'backend', materialSlug: null }),
    10 * 60000,
  );
  assert.equal(
    interviewElapsed(timing, now, { sectionKey: 'backend', materialSlug: 'q1' }),
    8 * 60000,
  );
  assert.equal(interviewElapsed(timing, now, { sectionKey: 'other', materialSlug: 'q1' }), 0);
  assert.equal(formatInterviewElapsed(128000), '2:08');
});

void test('finished intervals do not grow and an interview without timing has no invented duration', () => {
  const timing = {
    status: 4 as const,
    observedAt: '2026-11-10T10:15:00Z',
    slices: [
      {
        sectionKey: 'intro',
        materialSlug: null,
        startedAt: '2026-11-10T10:00:00Z',
        endedAt: '2026-11-10T10:01:30Z',
      },
    ],
  };
  assert.equal(interviewElapsed(timing, Date.parse('2026-11-10T12:00:00Z')), 90000);
  assert.equal(interviewElapsed({ ...timing, slices: [] }, Date.parse(timing.observedAt)), 0);
});

void test('automatic navigation follows only a running clock and distinguishes sections containing the same question', () => {
  const timing = {
    status: 2,
    observedAt: '2026-11-10T10:00:00Z',
    slices: [
      { sectionKey: 'tech', materialSlug: 'q1', startedAt: '2026-11-10T10:00:00Z', endedAt: null },
    ],
  };
  assert.equal(
    shouldFollowInterviewTopic(timing, { sectionKey: 'tech', materialSlug: 'q1' }),
    false,
  );
  assert.equal(
    shouldFollowInterviewTopic(timing, { sectionKey: 'tech', materialSlug: 'q2' }),
    true,
  );
  assert.equal(
    shouldFollowInterviewTopic(timing, { sectionKey: 'backup', materialSlug: 'q1' }),
    true,
  );
  for (const status of [1, 3, 4])
    assert.equal(
      shouldFollowInterviewTopic({ ...timing, status }, { sectionKey: 'tech', materialSlug: 'q2' }),
      false,
    );
});

void test('topic budget warns in the last fifth and expires exactly at the estimate', () => {
  assert.equal(interviewBudgetStatus(0, null), 'unknown');
  assert.equal(interviewBudgetStatus(47999, 1), 'available');
  assert.equal(interviewBudgetStatus(48000, 1), 'running-out');
  assert.equal(interviewBudgetStatus(59999, 1), 'running-out');
  assert.equal(interviewBudgetStatus(60000, 1), 'exhausted');
  assert.equal(interviewBudgetStatus(61000, 1), 'exhausted');
});
