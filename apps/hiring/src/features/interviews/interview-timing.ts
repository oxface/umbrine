import type { components } from '@umbrine/api-client/schema';
import type { InterviewFocus } from './interview-workspace.js';

type Timing = components['schemas']['InterviewTiming'];
export const interviewClockStatus = { notStarted: 1, running: 2, paused: 3, finished: 4 } as const;
export const interviewClockAction = { start: 1, pause: 2, finish: 3 } as const;

/** Revisited topics accumulate their intervals; paused time and ordinary navigation count nowhere. */
export function interviewElapsed(timing: Timing, now: number, focus?: InterviewFocus) {
  return timing.slices.reduce((total, slice) => {
    if (
      focus &&
      (slice.sectionKey !== focus.sectionKey ||
        (focus.materialSlug !== null && slice.materialSlug !== focus.materialSlug))
    )
      return total;
    const end = slice.endedAt ? Date.parse(slice.endedAt) : now;
    return total + Math.max(0, end - Date.parse(slice.startedAt));
  }, 0);
}

export function formatInterviewElapsed(milliseconds: number) {
  const seconds = Math.floor(Math.max(0, milliseconds) / 1000);
  return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;
}

/** Navigation changes shared timing only while running and only when the selected topic differs. */
export function shouldFollowInterviewTopic(timing: Timing, focus: InterviewFocus) {
  const active = timing.slices.find((slice) => !slice.endedAt);
  return (
    timing.status === interviewClockStatus.running &&
    (active?.sectionKey !== focus.sectionKey || active?.materialSlug !== focus.materialSlug)
  );
}

/** Warn for the last fifth of a known budget; the exact boundary is exhausted, including after pause. */
export function interviewBudgetStatus(elapsed: number, minutes: number | null | undefined) {
  if (minutes == null || minutes <= 0) return 'unknown';
  const budget = minutes * 60000;
  if (elapsed >= budget) return 'exhausted';
  return elapsed >= budget * 0.8 ? 'running-out' : 'available';
}
