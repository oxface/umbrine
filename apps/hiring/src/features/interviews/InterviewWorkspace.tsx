import { ContextHelp } from '@umbrine/app-shell/help';
import {
  ResizablePanelGroup,
  ResizablePanel,
  ResizableHandle,
} from '@umbrine/ui/components/resizable';
import { useState, type ReactNode } from 'react';
import { Link, useNavigate } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import {
  ListTreeIcon,
  PanelRightIcon,
  Maximize2Icon,
  Minimize2Icon,
  ClipboardListIcon,
  FilePenLineIcon,
  ArrowLeftIcon,
} from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
} from '@umbrine/ui/components/sheet';
import { HiringSaveControls } from '../shared/HiringSaveControls';
import { useRecordEditor as useHiringRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { interviewsApi, type InterviewNotes, type InterviewSession } from './api';
import { useInterviewClock } from './useInterviewClock';
import { useInterviewTime } from './useInterviewTime';
import { InterviewClock } from './InterviewClock';
import { InterviewNotesReview } from './InterviewNotesReview';
import { InterviewReferenceEditor } from './InterviewReferenceEditor';
import { InterviewAgenda } from './InterviewAgenda';
import { InterviewQuestionPanel } from './InterviewQuestionPanel';
import { InterviewReferencePanel } from './InterviewReferencePanel';
import { InterviewNotesEditor } from './InterviewNotesEditor';
import { InterviewGuidancePanel } from './InterviewMaterialDetails';
import {
  interviewAgenda,
  newInterviewObservation,
  notesForInterviewFocus,
} from './interview-workspace';
import type { InterviewFocus } from './interview-workspace';
import { useInterviewWorkspace } from './useInterviewWorkspace';

export function InterviewWorkspace({
  organizationSlug,
  session,
  tools,
}: {
  organizationSlug: string;
  session: InterviewSession;
  tools: ReactNode;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const query = useQuery({
    queryKey: ['interview-notes', account.user.id, organizationSlug, session.slug],
    queryFn: () => interviewsApi.notes(organizationSlug, session.slug),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $['interviews.loading'])}>
      {(record) => (
        <WorkspaceRecord
          key={`${account.user.id}:${session.slug}`}
          organizationSlug={organizationSlug}
          session={session}
          initial={record}
          tools={tools}
        />
      )}
    </QueryContent>
  );
}

function WorkspaceRecord({
  organizationSlug,
  session,
  initial,
  tools,
}: {
  organizationSlug: string;
  session: InterviewSession;
  initial: InterviewNotes;
  tools: ReactNode;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const editor = useHiringRecordEditor({
    initial,
    editable: true,
    queryKey: ['interview-notes', account.user.id, organizationSlug, session.slug],
    historyKey: ['interview-notes-history', account.user.id, organizationSlug, session.slug],
    valuesOf: (record) => ({ generalNotes: record.generalNotes, evidence: record.evidence }),
    saveRecord: (values, record) =>
      interviewsApi.saveNotes(organizationSlug, session.slug, {
        ...values,
        expectedVersion: record.version,
      }),
    loadRecord: () => interviewsApi.notes(organizationSlug, session.slug),
  });
  const navigate = useNavigate();
  const [reviewing, setReviewing] = useState(false);
  const [expanded, setExpanded] = useState(false);
  const entries = interviewAgenda(session);
  const workspace = useInterviewWorkspace(
    `umbrine:interview-workspace:${JSON.stringify([account.user.id, organizationSlug, session.slug])}`,
    entries,
  );
  const current = workspace.current;
  const now = useInterviewTime(session.timing);
  const clock = useInterviewClock(
    organizationSlug,
    session,
    () => {
      void navigate({
        to: '/organizations/$organizationSlug/interviews/$interviewSlug/report',
        params: { organizationSlug, interviewSlug: session.slug },
      });
    },
    () => setReviewing(false),
  );
  const selectTopic = (entry: (typeof entries)[number]) => {
    workspace.select(entry);
    clock.followTopic(entry.focus);
  };
  const currentIndex = entries.findIndex((entry) => entry.key === current?.key);
  const error = editor.save.error ?? editor.reload.error;
  const canAdd = editor.values.evidence.length < 500;
  const notes = (focus: InterviewFocus | null, label: string) => (
    <InterviewNotesEditor
      key={focus ? JSON.stringify(focus) : 'other'}
      session={session}
      label={label}
      canAdd={canAdd}
      notes={notesForInterviewFocus(editor.values.evidence, focus)}
      onAdd={(text) =>
        editor.form.setFieldValue('evidence', (items) => [
          ...items,
          newInterviewObservation(session, focus, text, crypto.randomUUID()),
        ])
      }
      onChange={(id, text) =>
        editor.form.setFieldValue('evidence', (items) =>
          items.map((item) => (item.id === id ? { ...item, text } : item)),
        )
      }
      onRemove={(id) =>
        editor.form.setFieldValue('evidence', (items) => items.filter((item) => item.id !== id))
      }
    />
  );
  const agenda = (
    <InterviewAgenda
      session={session}
      entries={entries}
      currentKey={current?.key}
      evidence={editor.values.evidence}
      onSelect={selectTopic}
    />
  );
  const generalNotes = (
    <editor.form.Field name="generalNotes">
      {(field) => (
        <FormTextField
          field={field}
          rows={8}
          className="h-full min-h-48 grid-rows-[auto_minmax(0,1fr)] [&_textarea]:h-full [&_textarea]:min-h-40 [&_textarea]:field-sizing-fixed [&_textarea]:resize-none"
          maxLength={128000}
          label={t(($) => $['interviews.generalNotes'])}
        />
      )}
    </editor.form.Field>
  );
  const reference = (
    <InterviewReferencePanel
      session={session}
      actions={
        session.canManage ? (
          <InterviewReferenceEditor organizationSlug={organizationSlug} session={session} />
        ) : undefined
      }
    >
      {generalNotes}
      {notesForInterviewFocus(editor.values.evidence, null).length > 0 && (
        <div className="mt-5">
          <InterviewGuidancePanel title={t(($) => $['interviews.otherObservations'])}>
            {notes(
              null,
              t(($) => $['interviews.otherObservations']),
            )}
          </InterviewGuidancePanel>
        </div>
      )}
    </InterviewReferencePanel>
  );
  const indexOfPrevious = currentIndex - 1;
  const indexOfNext = currentIndex + 1;
  const content = (
    <section
      aria-label={t(($) => $['interviews.workspace'])}
      className="flex min-h-0 min-w-0 flex-1 flex-col gap-3"
      onKeyDown={(event) => {
        if (
          reviewing ||
          !event.altKey ||
          event.ctrlKey ||
          event.metaKey ||
          (event.target instanceof HTMLElement &&
            event.target.closest('input,textarea,select,[contenteditable], [role=combobox]'))
        )
          return;
        const next =
          event.key === 'ArrowLeft'
            ? entries[indexOfPrevious]
            : event.key === 'ArrowRight'
              ? entries[indexOfNext]
              : undefined;
        if (next) {
          event.preventDefault();
          selectTopic(next);
        }
      }}
    >
      <header
        role="group"
        aria-label={t(($) => $['interviews.controls'])}
        className="grid shrink-0 gap-2"
      >
        <div className="flex min-w-0 items-center gap-2">
          <Link
            to="/organizations/$organizationSlug/interviews"
            params={{ organizationSlug }}
            aria-label={t(($) => $['interviews.title'])}
            className="inline-flex size-8 shrink-0 items-center justify-center rounded-md hover:bg-accent"
          >
            <ArrowLeftIcon aria-hidden="true" className="size-4" />
          </Link>
          <div className="flex min-w-0 flex-1 items-baseline gap-3">
            <div className="flex min-w-0 items-start gap-2">
              <h1 className="m-0 truncate text-lg" title={session.candidateName}>
                {session.candidateName}
              </h1>
              <ContextHelp
                article="hiring/interview"
                section="notes"
                label={t(($) => $['interviews.title'])}
              />
            </div>
            <span
              className="hidden truncate text-xs text-muted-foreground sm:inline"
              title={session.name}
            >
              {session.openingName}
            </span>
          </div>
          <Button
            variant="ghost"
            size="icon-sm"
            aria-label={t(
              ($) => $[expanded ? 'interviews.exitExpanded' : 'interviews.expandWorkspace'],
            )}
            title={t(($) => $[expanded ? 'interviews.exitExpanded' : 'interviews.expandWorkspace'])}
            onClick={() => setExpanded((value) => !value)}
          >
            {expanded ? <Minimize2Icon aria-hidden="true" /> : <Maximize2Icon aria-hidden="true" />}
          </Button>
          {tools}
        </div>
        <div className="flex min-w-0 items-center justify-between gap-2">
          <div className="flex min-w-0 items-center gap-2">
            <Button
              variant={reviewing ? 'secondary' : 'outline'}
              size="icon-sm"
              aria-label={t(
                ($) => $[reviewing ? 'interviews.backToInterview' : 'interviews.reviewNotes'],
              )}
              title={t(
                ($) => $[reviewing ? 'interviews.backToInterview' : 'interviews.reviewNotes'],
              )}
              onClick={() => setReviewing((value) => !value)}
            >
              <ClipboardListIcon aria-hidden="true" />
            </Button>
            <div className="min-w-0" title={t(($) => $['interviews.privateHelp'])}>
              <HiringSaveControls
                dirty={editor.dirty}
                pending={editor.pending}
                error={error}
                onRetry={editor.retry}
                onDiscard={() => editor.reload.mutate()}
              />
            </div>
          </div>
          <InterviewClock
            session={session}
            current={current}
            clock={clock}
            now={now}
            canFinish={!editor.dirty && !editor.pending && !editor.save.error}
          />
        </div>
      </header>
      <ErrorMessage error={error ?? clock.error} />
      {reviewing ? (
        <InterviewNotesReview session={session} generalNotes={generalNotes} notes={notes} />
      ) : (
        <ResizablePanelGroup
          orientation="horizontal"
          disabled={!workspace.wide}
          className="min-h-0 min-w-0 flex-1"
        >
          <ResizablePanel
            id="agenda"
            defaultSize="20%"
            minSize={workspace.wide ? 180 : 0}
            maxSize={workspace.wide ? '30%' : undefined}
            style={workspace.wide ? undefined : { display: 'none' }}
          >
            <aside className="h-full overflow-y-auto overscroll-contain rounded-xl border border-border bg-card p-3">
              {workspace.wide && agenda}
            </aside>
          </ResizablePanel>
          <ResizableHandle
            aria-label={t(($) => $['interviews.resizeAgenda'])}
            disabled={!workspace.wide}
            style={workspace.wide ? undefined : { display: 'none' }}
          />
          <ResizablePanel
            id="question"
            defaultSize="50%"
            minSize={workspace.wide ? 320 : 0}
            className="flex min-h-0 flex-col"
          >
            <InterviewQuestionPanel
              session={session}
              now={now}
              current={current}
              position={currentIndex + 1}
              total={entries.length}
              scrollPositions={workspace.scrollPositions}
              onRememberScroll={workspace.rememberScroll}
              tools={
                !workspace.wide && (
                  <>
                    <Button
                      size="icon-sm"
                      variant="ghost"
                      aria-label={t(($) => $['interviews.agenda'])}
                      title={t(($) => $['interviews.agenda'])}
                      onClick={() => workspace.setAgendaOpen(true)}
                    >
                      <ListTreeIcon aria-hidden="true" />
                    </Button>
                    <Button
                      size="icon-sm"
                      variant="ghost"
                      aria-label={t(($) => $['interviews.referenceAndNotes'])}
                      title={t(($) => $['interviews.referenceAndNotes'])}
                      onClick={() => workspace.setReferenceOpen(true)}
                    >
                      <PanelRightIcon aria-hidden="true" />
                      {editor.values.generalNotes.trim() && (
                        <FilePenLineIcon aria-hidden="true" className="size-3 text-primary" />
                      )}
                    </Button>
                  </>
                )
              }
              notes={
                current
                  ? notes(
                      current.focus,
                      t(
                        ($) =>
                          $[
                            current.material
                              ? 'interviews.questionNotes'
                              : 'interviews.sectionNotes'
                          ],
                      ),
                    )
                  : null
              }
              onPrevious={
                entries[indexOfPrevious] ? () => selectTopic(entries[indexOfPrevious]!) : undefined
              }
              onNext={entries[indexOfNext] ? () => selectTopic(entries[indexOfNext]!) : undefined}
            />
          </ResizablePanel>
          <ResizableHandle
            aria-label={t(($) => $['interviews.resizeReference'])}
            disabled={!workspace.wide}
            style={workspace.wide ? undefined : { display: 'none' }}
          />
          <ResizablePanel
            id="reference"
            defaultSize="30%"
            minSize={workspace.wide ? 300 : 0}
            style={workspace.wide ? undefined : { display: 'none' }}
          >
            <aside className="h-full min-h-0 rounded-xl border border-border bg-card p-4">
              {workspace.wide && reference}
            </aside>
          </ResizablePanel>
        </ResizablePanelGroup>
      )}
      {!reviewing && !workspace.wide && (
        <>
          <Sheet open={workspace.agendaOpen} onOpenChange={workspace.setAgendaOpen}>
            <SheetContent side="responsive" className="h-[90dvh]">
              <SheetHeader>
                <SheetTitle>{t(($) => $['interviews.agenda'])}</SheetTitle>
                <SheetDescription>{t(($) => $['interviews.agendaHelp'])}</SheetDescription>
              </SheetHeader>
              <div className="min-h-0 flex-1 overflow-y-auto overscroll-contain p-4 pt-0">
                {agenda}
              </div>
            </SheetContent>
          </Sheet>
          <Sheet open={workspace.referenceOpen} onOpenChange={workspace.setReferenceOpen}>
            <SheetContent side="responsive" className="h-[90dvh]">
              <SheetHeader>
                <SheetTitle>{t(($) => $['interviews.referenceAndNotes'])}</SheetTitle>
                <SheetDescription>{t(($) => $['interviews.privateHelp'])}</SheetDescription>
              </SheetHeader>
              <div className="min-h-0 flex-1 p-4 pt-0">{reference}</div>
            </SheetContent>
          </Sheet>
        </>
      )}
    </section>
  );
  return (
    <Sheet open={expanded} onOpenChange={setExpanded}>
      {!expanded && content}
      {expanded && (
        <SheetContent side="fullscreen" showCloseButton={false} className="bg-background p-3">
          <SheetHeader className="sr-only">
            <SheetTitle>{t(($) => $['interviews.workspace'])}</SheetTitle>
            <SheetDescription>{t(($) => $['interviews.privateHelp'])}</SheetDescription>
          </SheetHeader>
          {content}
        </SheetContent>
      )}
    </Sheet>
  );
}
