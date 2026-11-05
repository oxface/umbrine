import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { SaveIcon } from 'lucide-react';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Button } from '@umbrine/ui/components/button';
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
import { PreparationSection } from './PreparationSection';
import { PreparationFeasibility } from './PreparationFeasibility';

export function InterviewPreparationView({
  organizationSlug,
  considerationSlug,
  editable,
}: {
  organizationSlug: string;
  considerationSlug: string;
  editable: boolean;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const query = useQuery({
    queryKey: ['interview-preparation', account.user.id, organizationSlug, considerationSlug],
    queryFn: () => preparationApi.get(organizationSlug, considerationSlug),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $['interviewPreparation.loading'])}>
      {(record) => (
        <PreparationRecord
          key={`${organizationSlug}:${considerationSlug}`}
          organizationSlug={organizationSlug}
          initial={record}
          editable={editable}
        />
      )}
    </QueryContent>
  );
}
function PreparationRecord({
  organizationSlug,
  initial,
  editable,
}: {
  organizationSlug: string;
  initial: InterviewPreparation;
  editable: boolean;
}) {
  const { t } = useTranslation('hiring');
  const { t: common } = useTranslation('common');
  const editor = useInterviewPreparationEditor(organizationSlug, initial, editable);
  const [discarding, setDiscarding] = useState(false);
  return (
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
              <Button variant="ghost" disabled={editor.pending} onClick={() => setDiscarding(true)}>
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
      <Link
        className="text-sm underline"
        to="/organizations/$organizationSlug/openings/$openingSlug"
        params={{ organizationSlug, openingSlug: editor.record.blueprint.openingSlug }}
      >
        {t(($) => $['interviewPreparation.openBlueprint'])}
      </Link>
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
      {editor.sections.map((section, index) => (
        <PreparationSection
          key={section.section.key}
          organizationSlug={organizationSlug}
          record={editor.record}
          value={section}
          editable={editor.editable}
          onChange={(next) => editor.update(index, next)}
        />
      ))}
      <PreparationFeasibility record={editor.record} pending={editor.dirty} />
      <AlertDialog open={discarding} onOpenChange={setDiscarding}>
        <AlertDialogContent>
          <AlertDialogTitle>{t(($) => $['interviewPreparation.discard'])}</AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $['interviewPreparation.discardHelp'])}
          </AlertDialogDescription>
          <AlertDialogFooter>
            <AlertDialogCancel>{common(($) => $['actions.cancel'])}</AlertDialogCancel>
            <AlertDialogAction
              onClick={() => {
                setDiscarding(false);
                editor.discard.mutate();
              }}
            >
              {t(($) => $['interviewPreparation.discard'])}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}
