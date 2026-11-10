import { useLayoutEffect, useRef, type ReactNode, type RefObject } from 'react';
import { ArrowLeftIcon, ArrowRightIcon, TimerIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { Markdown } from '@umbrine/ui/components/markdown';
import { interviewElapsed, formatInterviewElapsed } from './interview-timing';
import type { InterviewSession } from './api';
import type { InterviewAgendaEntry } from './interview-workspace';
import { InterviewCriterionDetails, InterviewMaterialDetails } from './InterviewMaterialDetails';

export function InterviewQuestionPanel({
  session,
  now,
  current,
  position,
  total,
  scrollPositions,
  onRememberScroll,
  notes,
  tools,
  onPrevious,
  onNext,
}: {
  session: InterviewSession;
  now: number;
  current: InterviewAgendaEntry | undefined;
  position: number;
  total: number;
  scrollPositions: RefObject<Record<string, number>>;
  onRememberScroll: (key: string, top: number) => void;
  notes: ReactNode;
  tools?: ReactNode;
  onPrevious: (() => void) | undefined;
  onNext: (() => void) | undefined;
}) {
  const { t } = useTranslation('hiring');
  const centre = useRef<HTMLDivElement>(null);
  const estimatedMinutes = current?.material
    ? (current.material.plannedMinutes ?? current.material.content.text.estimatedMinutes)
    : current?.section.minutes;
  useLayoutEffect(() => {
    if (centre.current) centre.current.scrollTop = scrollPositions.current[current?.key ?? ''] ?? 0;
  }, [current?.key, scrollPositions]);
  return (
    <Card
      role="region"
      aria-label={t(($) => $['interviews.currentTopic'])}
      className="min-w-0 flex-1 overflow-hidden [--card-spacing:--spacing(4)]"
    >
      <CardContent className="flex h-full min-h-0 flex-col gap-4 pt-2">
        <div className="flex items-center gap-2 border-b border-border pb-2">
          {tools}
          <div className="ml-auto flex items-center gap-2">
            <Button
              variant="ghost"
              size="icon-sm"
              aria-label={t(($) => $['interviews.previous'])}
              title={t(($) => $['interviews.previous'])}
              disabled={!onPrevious}
              onClick={onPrevious}
            >
              <ArrowLeftIcon aria-hidden="true" />
            </Button>
            <span className="text-xs text-muted-foreground">
              {position} / {total}
            </span>
            <Button
              variant="ghost"
              size="icon-sm"
              aria-label={t(($) => $['interviews.next'])}
              title={t(($) => $['interviews.next'])}
              disabled={!onNext}
              onClick={onNext}
            >
              <ArrowRightIcon aria-hidden="true" />
            </Button>
          </div>
        </div>
        <div
          ref={centre}
          role="region"
          aria-label={t(($) => $['interviews.discussionReference'])}
          className="min-h-0 flex-1 overflow-y-auto overscroll-contain pr-1"
          onScroll={(event) => {
            if (current) onRememberScroll(current.key, event.currentTarget.scrollTop);
          }}
        >
          {current ? (
            <div className="grid min-w-0 gap-6">
              <header className="grid gap-2">
                <p className="m-0 flex items-center justify-between gap-3 text-xs font-medium text-muted-foreground">
                  <span>
                    {current.section.title}
                    {current.material?.isBackup ? ` · ${t(($) => $['interviews.backup'])}` : ''}
                  </span>
                  {session.timing.slices.length > 0 && (
                    <span
                      role="timer"
                      aria-label={t(
                        ($) =>
                          $[
                            current.material ? 'interviews.questionTime' : 'interviews.sectionTime'
                          ],
                      )}
                      className="flex shrink-0 items-center gap-1 tabular-nums"
                      title={t(
                        ($) =>
                          $[
                            current.material ? 'interviews.questionTime' : 'interviews.sectionTime'
                          ],
                      )}
                    >
                      <TimerIcon aria-hidden="true" className="size-3" />
                      {formatInterviewElapsed(interviewElapsed(session.timing, now, current.focus))}
                    </span>
                  )}
                </p>
                <h2 className="m-0 text-xl font-semibold wrap-break-word">
                  {current.material?.content.text.name ?? current.section.title}
                </h2>
                <p className="m-0 text-sm text-muted-foreground">
                  {(current.material ? [current.material.personId] : current.section.participantIds)
                    .map(
                      (id) =>
                        session.participants.find((person) => person.personId === id)?.displayName,
                    )
                    .filter(Boolean)
                    .join(', ')}
                  {estimatedMinutes != null
                    ? ` · ${t(($) => $['interviews.minutes'], { count: Number(estimatedMinutes) })}`
                    : ` · ${t(($) => $['content.durationUnknown'])}`}
                </p>
              </header>
              {current.material ? (
                <InterviewMaterialDetails session={session} material={current.material} />
              ) : (
                <>
                  <Markdown>{current.section.objective}</Markdown>
                  {current.section.deliveryNotes && (
                    <Markdown>{current.section.deliveryNotes}</Markdown>
                  )}
                  {session.criteria
                    .filter((criterion) => current.section.criterionSlugs.includes(criterion.slug))
                    .map((criterion) => (
                      <InterviewCriterionDetails key={criterion.slug} criterion={criterion} />
                    ))}
                </>
              )}
            </div>
          ) : (
            <p className="text-sm text-muted-foreground">{t(($) => $['interviews.emptyAgenda'])}</p>
          )}
        </div>
        {current && (
          <section
            className="max-h-[45%] min-h-40 shrink-0 overflow-y-auto border-t border-border pt-3"
            aria-label={t(($) => $['interviews.currentNotes'])}
          >
            {notes}
          </section>
        )}
      </CardContent>
    </Card>
  );
}
