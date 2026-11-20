import type { ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { StageHandoffNotes } from '../workflows/StageHandoffNotes';
import { Markdown } from '@umbrine/ui/components/markdown';
import type { InterviewSession } from './api';

export function InterviewReferencePanel({
  session,
  children,
  actions,
}: {
  session: InterviewSession;
  children: ReactNode;
  actions?: ReactNode;
}) {
  const { t } = useTranslation('hiring');
  return (
    <div className="flex h-full min-h-0 flex-col gap-5">
      <section
        className="grid max-h-[45dvh] shrink-0 gap-3 overflow-y-auto overscroll-contain pr-1 xl:max-h-[45%]"
        aria-label={t(($) => $['interviews.candidateReference'])}
      >
        <h2 className="m-0 text-base font-semibold">{session.candidateName}</h2>
        <p className="m-0 text-sm text-muted-foreground">{session.openingName}</p>
        {session.sharedContext ? (
          <Markdown>{session.sharedContext}</Markdown>
        ) : !session.stageHandoffs?.length ? (
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['interviews.noSharedContext'])}
          </p>
        ) : null}
        <StageHandoffNotes handoffs={session.stageHandoffs ?? []} />
        {actions}
      </section>
      <section
        className="flex min-h-48 flex-1 flex-col overflow-y-auto overscroll-contain pr-1 [&>div:first-child]:flex-1"
        aria-label={t(($) => $['interviews.generalNotes'])}
      >
        {children}
      </section>
    </div>
  );
}
