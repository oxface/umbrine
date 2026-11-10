import { useEffect, useState } from 'react';
import type { InterviewSession } from './api';
import { interviewClockStatus } from './interview-timing';

/** One server-anchored tick for every timer in the workspace, independent of the device's wall clock. */
export function useInterviewTime(timing: InterviewSession['timing']) {
  const { observedAt, status } = timing;
  const observed = Date.parse(observedAt);
  const [tick, setTick] = useState(() => ({ observedAt, status, now: observed }));
  const now = tick.observedAt === observedAt && tick.status === status ? tick.now : observed;

  useEffect(() => {
    if (status !== interviewClockStatus.running) return;
    const origin = performance.now();
    const interval = window.setInterval(
      () => setTick({ observedAt, status, now: observed + performance.now() - origin }),
      1000,
    );
    return () => window.clearInterval(interval);
  }, [observedAt, observed, status]);

  return now;
}
