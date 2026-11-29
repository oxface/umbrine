import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import type { QueryKey } from '@tanstack/react-query';
import {
  MoreHorizontalIcon,
  ListTreeIcon,
  UsersIcon,
  HistoryIcon,
  NotebookPenIcon,
  ExternalLinkIcon,
} from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import {
  DropdownMenu,
  DropdownMenuTrigger,
  DropdownMenuContent,
  DropdownMenuItem,
} from '@umbrine/ui/components/dropdown-menu';
import { Sheet, SheetContent, SheetHeader, SheetTitle } from '@umbrine/ui/components/sheet';
import type { InterviewSession } from './api';
import { InterviewPublishedReports } from './reports/InterviewPublishedReports';
import { InterviewSessionPlan } from './InterviewSessionPlan';
import { InterviewSharing } from './InterviewSharing';
import { InterviewHistory } from './InterviewHistory';

type Panel = 'plan' | 'sharing' | 'history' | 'notes' | 'reports';

export function InterviewSessionTools({
  organizationSlug,
  session,
  queryKey,
}: {
  organizationSlug: string;
  session: InterviewSession;
  queryKey: QueryKey;
}) {
  const { t } = useTranslation('hiring');
  const [panel, setPanel] = useState<Panel | null>(null);
  const items = [
    { id: 'reports', label: t(($) => $['report.publishedAssessments']), icon: NotebookPenIcon },
    { id: 'plan', label: t(($) => $['interviews.plan']), icon: ListTreeIcon },
    { id: 'sharing', label: t(($) => $['interviews.sharing']), icon: UsersIcon },
    { id: 'history', label: t(($) => $['interviews.history']), icon: HistoryIcon },
    { id: 'notes', label: t(($) => $['interviews.notesHistory']), icon: NotebookPenIcon },
  ] as const;
  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger
          render={<Button variant="ghost" size="icon-sm" />}
          aria-label={t(($) => $['interviews.actions'])}
          title={t(($) => $['interviews.actions'])}
        >
          <MoreHorizontalIcon aria-hidden="true" />
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end" className="w-60">
          <DropdownMenuItem
            render={
              <Link
                to="/organizations/$organizationSlug/interviews/$interviewSlug/report"
                params={{ organizationSlug, interviewSlug: session.slug }}
              />
            }
          >
            <NotebookPenIcon aria-hidden="true" />
            {t(($) => $['report.assessment'])}
          </DropdownMenuItem>
          {items.map((item) => (
            <DropdownMenuItem key={item.id} onClick={() => setPanel(item.id)}>
              <item.icon aria-hidden="true" />
              {item.label}
            </DropdownMenuItem>
          ))}
          {session.considerationSlug && (
            <DropdownMenuItem
              render={
                <Link
                  to="/organizations/$organizationSlug/considerations/$considerationSlug"
                  params={{ organizationSlug, considerationSlug: session.considerationSlug }}
                  search={{ tab: Number(session.activityKey) > 0 ? 'pipeline' : 'interviews' }}
                />
              }
            >
              <ExternalLinkIcon aria-hidden="true" />
              {t(
                ($) =>
                  $[Number(session.activityKey) > 0 ? 'workflow.returnToStage' : 'interviews.case'],
              )}
            </DropdownMenuItem>
          )}
        </DropdownMenuContent>
      </DropdownMenu>
      <Sheet
        open={panel !== null}
        onOpenChange={(open) => {
          if (!open) setPanel(null);
        }}
      >
        <SheetContent
          side="responsive"
          className="h-[90dvh] sm:data-[side=responsive]:w-[min(48rem,90vw)]"
        >
          <SheetHeader>
            <SheetTitle>{items.find((item) => item.id === panel)?.label}</SheetTitle>
          </SheetHeader>
          <div className="min-h-0 flex-1 overflow-y-auto px-4 pb-4">
            {panel === 'reports' && (
              <InterviewPublishedReports
                organizationSlug={organizationSlug}
                interviewSlug={session.slug}
                staged={Number(session.activityKey) > 0}
              />
            )}
            {panel === 'plan' && <InterviewSessionPlan session={session} />}
            {panel === 'sharing' && (
              <InterviewSharing
                organizationSlug={organizationSlug}
                session={session}
                queryKey={queryKey}
              />
            )}
            {(panel === 'history' || panel === 'notes') && (
              <InterviewHistory
                key={panel}
                organizationSlug={organizationSlug}
                session={session}
                kind={panel === 'history' ? 'session' : 'notes'}
              />
            )}
          </div>
        </SheetContent>
      </Sheet>
    </>
  );
}
