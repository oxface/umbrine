import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { candidateOptions } from './candidate-options';
import type { ProjectAssignmentEnding } from './participation-api';
import { ProjectCollection, type ProjectColumn } from './ProjectCollection';
import { useAssignmentCandidates } from './useProjectAssignments';
import { useEndProject, usePreviewProjectEnding } from './useProjectLifecycle';

type EndingRow = ProjectAssignmentEnding & { id: string };

export function ProjectEndingPanel({
  organizationSlug,
  projectId,
  action,
  onClose,
}: {
  organizationSlug: string;
  projectId: string;
  action: 'complete' | 'cancel';
  onClose: () => void;
}) {
  const { t } = useTranslation('projects');
  const preview = usePreviewProjectEnding(organizationSlug, projectId);
  const end = useEndProject(organizationSlug, projectId);
  const candidates = useAssignmentCandidates(organizationSlug);
  const form = useForm({
    defaultValues: { endsOn: '', reason: '' },
    onSubmit: ({ value }) => {
      end.reset();
      preview.mutate(value.endsOn);
    },
  });
  const endsOn = useSelector(form.store, (state) => state.values.endsOn);
  const reason = useSelector(form.store, (state) => state.values.reason);
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const busy = preview.isPending || end.isPending;
  const rows = preview.variables === endsOn ? preview.data : undefined;
  const options = candidateOptions(candidates.data ?? [], ({ displayName, slug }) =>
    t(($) => $.personWithAddress, { person: displayName, address: slug }),
  );
  const names = new Map(options.map((person) => [person.value, person.label]));
  const personName = (assignment: ProjectAssignmentEnding) =>
    names.get(assignment.personId) ?? t(($) => $.unavailablePerson);
  const columns: ProjectColumn<EndingRow>[] = [
    {
      id: 'name',
      header: t(($) => $.person),
      accessorFn: personName,
      cell: ({ row }) => (
        <span className="block max-w-40 whitespace-normal wrap-break-word">
          {personName(row.original)}
        </span>
      ),
    },
    {
      id: 'responsibility',
      accessorKey: 'responsibility',
      header: t(($) => $.responsibility),
      cell: ({ row }) => (
        <span className="block max-w-48 whitespace-normal wrap-break-word">
          {row.original.responsibility}
        </span>
      ),
    },
    { id: 'startsOn', accessorKey: 'startsOn', header: t(($) => $.startDate) },
    {
      id: 'endsOn',
      header: t(($) => $.currentEndDate),
      accessorFn: (row) => row.endsOn ?? t(($) => $.noEndDate),
    },
  ];
  useUnsavedChanges(dirty || busy);

  const confirm = () => {
    if (!rows || busy) return;
    const body = {
      endsOn,
      assignments: rows.map(({ assignmentId, endsOn }) => ({ assignmentId, endsOn })),
    };
    end.mutate(action === 'cancel' ? { ...body, reason: reason.trim() } : body, {
      onSuccess: () => {
        form.reset();
        onClose();
      },
      onError: () => preview.reset(),
    });
  };

  return (
    <RecordPanel
      title={t(($) => $[action === 'complete' ? 'completeProject' : 'cancelProject'])}
      onClose={onClose}
      busy={busy}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <form.Field
          name="endsOn"
          validators={{
            onSubmit: ({ value }) => (value ? undefined : t(($) => $.requiredEndDate)),
          }}
        >
          {(field) => (
            <FormTextField field={field} label={t(($) => $.endDate)} type="date" disabled={busy} />
          )}
        </form.Field>
        {action === 'cancel' && (
          <form.Field name="reason">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.cancellationReason)}
                rows={3}
                maxLength={500}
                disabled={busy}
              />
            )}
          </form.Field>
        )}
        <ErrorMessage error={preview.error ?? end.error} />
        <Button
          type="submit"
          variant="outline"
          className="justify-self-start"
          disabled={!endsOn || busy}
        >
          {t(($) => $.reviewAssignmentEndings)}
        </Button>
        {rows && (
          <section aria-label={t(($) => $.assignmentEndings)} className="grid gap-3">
            <p role="status" className="m-0 text-sm text-muted-foreground">
              {rows.length
                ? t(($) => $.assignmentEndingSummary, { date: endsOn, count: rows.length })
                : t(($) => $.noAssignmentEndings)}
            </p>
            {rows.length > 0 && (
              <ProjectCollection
                columns={columns}
                rows={rows.map((row) => ({ ...row, id: row.assignmentId }))}
                label={t(($) => $.assignmentEndings)}
                searchLabel={t(($) => $.searchAssignments)}
                empty={t(($) => $.noAssignmentEndings)}
                recordLabel={personName}
                compact
              />
            )}
            <Button
              type="button"
              className="justify-self-start"
              variant={action === 'cancel' ? 'destructive' : 'default'}
              disabled={busy || (action === 'cancel' && !reason.trim())}
              onClick={confirm}
            >
              {t(
                ($) =>
                  $[
                    action === 'complete'
                      ? 'confirmProjectCompletion'
                      : 'confirmProjectCancellation'
                  ],
              )}
            </Button>
          </section>
        )}
      </form>
    </RecordPanel>
  );
}
