import { ButtonGroup } from '@umbrine/ui/components/button-group';
import {
  PlayIcon,
  PauseIcon,
  FlagIcon,
  TimerIcon,
  LoaderCircleIcon,
  TriangleAlertIcon,
} from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { type InterviewSession } from './api';
import type { useInterviewClock } from './useInterviewClock';
import type { InterviewAgendaEntry } from './interview-workspace';
import { formatInterviewElapsed, interviewElapsed, interviewClockStatus } from './interview-timing';

export function InterviewClock({
  session,
  current,
  clock,
  now,
  canFinish,
}: {
  session: InterviewSession;
  current?: InterviewAgendaEntry;
  clock: ReturnType<typeof useInterviewClock>;
  now: number;
  canFinish: boolean;
}) {
  const { t } = useTranslation('hiring');
  const timing = session.timing;
  const active = timing.slices.find((slice) => !slice.endedAt);
  const activeSection = session.sections.find((section) => section.key === active?.sectionKey);
  const activeMaterial = activeSection?.materials.find(
    (material) => material.slug === active?.materialSlug,
  );
  const measuredSection = activeSection ?? current?.section;
  const measuredMaterial = activeSection ? activeMaterial : current?.material;
  const total = interviewElapsed(timing, now);
  const sectionTime = measuredSection
    ? interviewElapsed(timing, now, { sectionKey: measuredSection.key, materialSlug: null })
    : 0;
  const questionTime =
    measuredSection && measuredMaterial
      ? interviewElapsed(timing, now, {
          sectionKey: measuredSection.key,
          materialSlug: measuredMaterial.slug,
        })
      : 0;
  const overTotal = session.totalMinutes != null && total >= Number(session.totalMinutes) * 60000;
  const overSection =
    measuredSection?.minutes != null && sectionTime >= Number(measuredSection.minutes) * 60000;
  const estimate =
    measuredMaterial?.plannedMinutes ?? measuredMaterial?.content.text.estimatedMinutes;
  const overQuestion = estimate != null && questionTime >= Number(estimate) * 60000;
  const statusLabel =
    timing.status === interviewClockStatus.running
      ? 'interviews.clockRunning'
      : timing.status === interviewClockStatus.paused
        ? 'interviews.clockPaused'
        : timing.status === interviewClockStatus.finished
          ? 'interviews.clockFinished'
          : 'interviews.clockNotStarted';
  const activeTitle = activeMaterial?.content.text.name ?? activeSection?.title;
  const overBudget = overTotal || overSection || overQuestion;
  const budgetDescription = [
    overTotal && t(($) => $['interviews.totalTime']),
    overSection && t(($) => $['interviews.sectionTime']),
    overQuestion && t(($) => $['interviews.questionTime']),
  ]
    .filter(Boolean)
    .join(', ');
  return (
    <section
      className="flex shrink-0 items-center gap-1 text-xs sm:gap-2"
      aria-label={t(($) => $['interviews.clock'])}
    >
      <span className="sr-only">{t(($) => $[statusLabel])}</span>
      <span
        className={
          overBudget ? 'flex items-center gap-1 text-destructive' : 'flex items-center gap-1'
        }
        title={`${t(($) => $[statusLabel])}${activeTitle ? ` · ${activeTitle}` : ''} · ${t(($) => $['interviews.sectionTime'])}: ${formatInterviewElapsed(sectionTime)} · ${t(($) => $['interviews.questionTime'])}: ${formatInterviewElapsed(questionTime)}`}
      >
        {clock.pending ? (
          <LoaderCircleIcon aria-hidden="true" className="size-3.5 animate-spin" />
        ) : (
          <TimerIcon aria-hidden="true" className="size-3.5" />
        )}
        <strong
          role="timer"
          aria-label={t(($) => $['interviews.totalTime'])}
          className="tabular-nums"
        >
          {formatInterviewElapsed(total)}
        </strong>
        {session.totalMinutes != null && (
          <span className="hidden sm:inline">
            / {t(($) => $['interviews.minutes'], { count: Number(session.totalMinutes) })}
          </span>
        )}
      </span>
      {overBudget && (
        <TriangleAlertIcon
          className="size-4 text-destructive"
          role="img"
          aria-label={`${t(($) => $['interviews.overBudget'])} ${budgetDescription}`}
        >
          <title>{`${t(($) => $['interviews.overBudget'])} ${budgetDescription}`}</title>
        </TriangleAlertIcon>
      )}
      {overBudget && (
        <span role="status" className="sr-only">
          {t(($) => $['interviews.overBudget'])} {budgetDescription}
        </span>
      )}
      {session.canManage && (
        <ButtonGroup aria-label={t(($) => $['interviews.clock'])}>
          {timing.status === interviewClockStatus.running ? (
            <Button
              variant="outline"
              size="sm"
              aria-label={t(($) => $['interviews.pauseClock'])}
              title={t(($) => $['interviews.pauseClock'])}
              disabled={clock.pending}
              onClick={clock.pause}
            >
              <PauseIcon aria-hidden="true" />
              <span className="hidden sm:inline">{t(($) => $['interviews.pauseClock'])}</span>
            </Button>
          ) : (
            <Button
              variant="outline"
              size="sm"
              aria-label={t(
                ($) =>
                  $[
                    timing.status === interviewClockStatus.notStarted
                      ? 'interviews.startClock'
                      : 'interviews.continueClock'
                  ],
              )}
              title={t(
                ($) =>
                  $[
                    timing.status === interviewClockStatus.notStarted
                      ? 'interviews.startClock'
                      : 'interviews.continueClock'
                  ],
              )}
              disabled={!current || clock.pending}
              onClick={() => current && clock.start(current.focus)}
            >
              <PlayIcon aria-hidden="true" />
              <span className="hidden sm:inline">
                {t(
                  ($) =>
                    $[
                      timing.status === interviewClockStatus.notStarted
                        ? 'interviews.startClock'
                        : 'interviews.continueClock'
                    ],
                )}
              </span>
            </Button>
          )}
          {timing.status !== interviewClockStatus.finished && (
            <Button
              variant="outline"
              size="sm"
              aria-label={t(($) => $['interviews.finishClock'])}
              title={t(($) => $['interviews.finishClock'])}
              disabled={clock.pending || !canFinish}
              onClick={clock.finish}
            >
              <FlagIcon aria-hidden="true" />
              <span className="hidden sm:inline">{t(($) => $['interviews.finishClock'])}</span>
            </Button>
          )}
        </ButtonGroup>
      )}
    </section>
  );
}
