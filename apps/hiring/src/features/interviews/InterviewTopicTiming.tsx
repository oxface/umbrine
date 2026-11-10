import { TimerIcon, TriangleAlertIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import {
  formatInterviewElapsed,
  interviewBudgetStatus,
  interviewElapsed,
} from './interview-timing';
import type { InterviewSession } from './api';
import type { InterviewAgendaEntry } from './interview-workspace';

export function InterviewTopicTiming({
  session,
  current,
  now,
}: {
  session: InterviewSession;
  current: InterviewAgendaEntry;
  now: number;
}) {
  const { t } = useTranslation('hiring');
  if (!session.timing.slices.length) return null;
  const elapsed = interviewElapsed(session.timing, now, current.focus);
  const minutes = current.material
    ? (current.material.plannedMinutes ?? current.material.content.text.estimatedMinutes)
    : current.section.minutes;
  const status = interviewBudgetStatus(elapsed, minutes == null ? null : Number(minutes));
  const warning = status === 'running-out' || status === 'exhausted';
  return (
    <div
      className={`flex flex-wrap items-center gap-2 text-xs ${status === 'exhausted' ? 'text-destructive' : 'text-muted-foreground'}`}
    >
      <span
        role="timer"
        aria-label={t(
          ($) => $[current.material ? 'interviews.questionTime' : 'interviews.sectionTime'],
        )}
        className="flex items-center gap-1 tabular-nums"
      >
        <TimerIcon aria-hidden="true" className="size-3.5" />
        {formatInterviewElapsed(elapsed)}
      </span>
      {minutes != null && (
        <span>/ {t(($) => $['interviews.minutes'], { count: Number(minutes) })}</span>
      )}
      {warning && (
        <span role="status" className="flex items-center gap-1 font-medium">
          <TriangleAlertIcon aria-hidden="true" className="size-3.5" />
          {t(
            ($) =>
              $[status === 'exhausted' ? 'interviews.topicTimeUp' : 'interviews.topicTimeAlmostUp'],
          )}
        </span>
      )}
    </div>
  );
}
