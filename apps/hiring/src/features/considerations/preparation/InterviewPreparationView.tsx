import { ListChecksIcon, SaveIcon, XIcon } from 'lucide-react';
import { AssistantWorkspace } from '@umbrine/assistant';
import { InterviewPreparationAssistant } from './InterviewPreparationAssistant';
import { useId, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogCancel,
  AlertDialogAction,
} from '@umbrine/ui/components/alert-dialog';
import { preparationApi, type InterviewPreparation } from './api';
import { useInterviewPreparationEditor } from './useInterviewPreparationEditor';
import { OpeningInterviewerPool } from '../../interviewers/OpeningInterviewerPool';
import { useHiringPermissions } from '../../../shared/access/useHiringPermissions';
import { PreparationSection } from './PreparationSection';
import { PreparationFeasibility } from './PreparationFeasibility';

export function InterviewPreparationView({
  organizationSlug,
  considerationSlug,
  editable,
  activityKey = 0,
}: {
  organizationSlug: string;
  considerationSlug: string;
  activityKey?: number;
  editable: boolean;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const query = useQuery({
    queryKey: [
      'interview-preparation',
      account.user.id,
      organizationSlug,
      considerationSlug,
      activityKey,
    ],
    queryFn: () => preparationApi.get(organizationSlug, considerationSlug, activityKey),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $['interviewPreparation.loading'])}>
      {(record) => (
        <PreparationRecord
          key={`${organizationSlug}:${considerationSlug}:${activityKey}`}
          organizationSlug={organizationSlug}
          initial={record}
          poolRefreshing={query.isFetching}
          editable={editable}
        />
      )}
    </QueryContent>
  );
}
function PreparationRecord({
  organizationSlug,
  initial,
  poolRefreshing,
  editable,
}: {
  organizationSlug: string;
  initial: InterviewPreparation;
  poolRefreshing: boolean;
  editable: boolean;
}) {
  const { t } = useTranslation('hiring');
  const { t: common } = useTranslation('common');
  const permissions = useHiringPermissions(organizationSlug);
  const [poolOpen, setPoolOpen] = useState(false);
  const [assistantPending, setAssistantPending] = useState(false);
  const editor = useInterviewPreparationEditor(
    organizationSlug,
    initial,
    editable,
    assistantPending,
  );
  const [discarding, setDiscarding] = useState(false);
  const checksId = useId();
  const warningSections = editor.record.analysis.filter(
    (section) => section.warningCodes.length > 0,
  ).length;
  const definition = (
    <div className="grid min-w-0 gap-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <h2 className="m-0 text-lg font-semibold">{t(($) => $['interviewPreparation.title'])}</h2>
        {editable && (
          <div className="flex flex-wrap items-center gap-3">
            <SaveStatus
              state={
                editor.save.error
                  ? 'error'
                  : editor.save.isPending
                    ? 'saving'
                    : editor.dirty || Number(editor.record.version) === 0
                      ? 'unsaved'
                      : 'saved'
              }
            />
            {(editor.dirty || editor.save.error) && (
              <Button
                variant="outline"
                disabled={editor.pending}
                onClick={() => setDiscarding(true)}
              >
                <XIcon aria-hidden="true" />
                {t(($) => $['interviewPreparation.discard'])}
              </Button>
            )}
            <Button
              disabled={
                editor.pending ||
                !editor.reviewedSources ||
                (!editor.dirty && !editor.record.isSourceChanged) ||
                !editor.sections.length
              }
              onClick={() => editor.save.mutate()}
            >
              <SaveIcon aria-hidden="true" />
              {t(($) => $['interviewPreparation.save'])}
            </Button>
          </div>
        )}
      </div>
      <p className="m-0 text-sm text-muted-foreground">
        {t(($) => $['interviewPreparation.help'])}
      </p>
      {Number(editor.record.activityKey) > 0 && editable && permissions.canMaintainOpenings ? (
        <div className="grid gap-3">
          <Button
            variant="outline"
            className="justify-self-start"
            aria-expanded={poolOpen}
            onClick={() => setPoolOpen((open) => !open)}
          >
            {t(($) => $[poolOpen ? 'pool.hideSetup' : 'pool.manageHere'])}
          </Button>
          {poolOpen && (
            <OpeningInterviewerPool
              organizationSlug={organizationSlug}
              openingSlug={editor.record.blueprint.openingSlug}
              canMaintain
              compact
            />
          )}
        </div>
      ) : (
        <Link
          className="text-sm underline"
          to="/organizations/$organizationSlug/openings/$openingSlug"
          params={{ organizationSlug, openingSlug: editor.record.blueprint.openingSlug }}
        >
          {t(($) => $['interviewPreparation.openBlueprint'])}
        </Link>
      )}
      <ErrorMessage error={editor.save.error ?? editor.discard.error} />
      {editor.record.isSourceChanged && (
        <div role="status" className="grid gap-3 rounded-lg border border-border bg-muted p-4">
          <p className="m-0 text-sm">{t(($) => $['interviewPreparation.sourcesChanged'])}</p>
          {editable && !editor.reviewedSources && (
            <Button
              variant="outline"
              className="justify-self-start"
              disabled={editor.pending}
              onClick={editor.reviewSources}
            >
              <ListChecksIcon aria-hidden="true" />
              {t(($) => $['interviewPreparation.reviewSources'])}
            </Button>
          )}
        </div>
      )}
      {editor.record.blueprint.isSourceChanged && (
        <p role="status" className="m-0 rounded-lg border border-border bg-muted p-4 text-sm">
          {t(($) => $['interviewPreparation.blueprintChanged'])}
        </p>
      )}
      {!editor.sections.length && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['interviewPreparation.empty'])}
        </p>
      )}
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-border bg-muted p-4">
        <p className="m-0 text-sm" role="status">
          {editor.dirty
            ? t(($) => $['interviewPreparation.saveToAnalyze'])
            : warningSections > 0
              ? t(($) => $['interviewPreparation.gapSummary'], { count: warningSections })
              : t(($) => $['interviewPreparation.noWarnings'])}
        </p>
        <a href={`#${checksId}`} className={buttonVariants({ variant: 'outline', size: 'sm' })}>
          <ListChecksIcon aria-hidden="true" />
          {t(($) => $['interviewPreparation.viewChecks'])}
        </a>
      </div>
      {editor.sections.map((section, index) => (
        <PreparationSection
          key={section.section.key}
          organizationSlug={organizationSlug}
          record={editor.record}
          value={section}
          editable={editor.editable}
          checksPending={editor.dirty}
          poolRefreshing={poolRefreshing}
          onChange={(next) => editor.update(index, next)}
        />
      ))}
      <div id={checksId} className="scroll-mt-4">
        <PreparationFeasibility
          organizationSlug={organizationSlug}
          record={editor.record}
          pending={editor.dirty}
        />
      </div>
      <AlertDialog open={discarding} onOpenChange={setDiscarding}>
        <AlertDialogContent>
          <AlertDialogTitle>{t(($) => $['interviewPreparation.discard'])}</AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $['interviewPreparation.discardHelp'])}
          </AlertDialogDescription>
          <AlertDialogFooter>
            <AlertDialogCancel>
              <XIcon aria-hidden="true" />
              {common(($) => $['actions.cancel'])}
            </AlertDialogCancel>
            <AlertDialogAction
              onClick={() => {
                setDiscarding(false);
                editor.discard.mutate();
              }}
            >
              <XIcon aria-hidden="true" />
              {t(($) => $['interviewPreparation.discard'])}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
  return editable ? (
    <AssistantWorkspace
      definitionLabel={t(($) => $['interviewPreparation.title'])}
      definition={definition}
      assistant={
        <InterviewPreparationAssistant
          organizationSlug={organizationSlug}
          editor={editor}
          onPendingChange={setAssistantPending}
        />
      }
    />
  ) : (
    definition
  );
}
