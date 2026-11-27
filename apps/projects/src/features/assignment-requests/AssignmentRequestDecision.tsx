import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useProjectCatalogue } from '../projects/useProjectCatalogue';
import type { AssignmentRequest } from './api';
import { useDecideAssignmentRequest } from './useAssignmentRequests';

export function AssignmentRequestDecision({
  organizationSlug,
  request,
  requester,
  onClose,
}: {
  organizationSlug: string;
  request: AssignmentRequest;
  requester: string;
  onClose: () => void;
}) {
  const { t } = useTranslation('projects');
  const catalogue = useProjectCatalogue(organizationSlug);
  const decide = useDecideAssignmentRequest(organizationSlug, request.id);
  const form = useForm({
    defaultValues: { outcome: 'assign', projectId: '', responsibility: '', reason: '' },
    onSubmit: async ({ value }) => {
      if (decide.isPending) return;
      const decision =
        value.outcome === 'assign'
          ? { projectId: value.projectId, responsibility: value.responsibility.trim() }
          : { reason: value.reason.trim() };
      try {
        await decide.mutateAsync(decision);
        form.reset();
        onClose();
      } catch {
        // Preserve the coordinator's selections to allow correction.
      }
    },
  });
  const outcome = useSelector(form.store, (state) => state.values.outcome);
  const ready = useSelector(form.store, ({ values }) =>
    values.outcome === 'assign'
      ? !!values.projectId && !!values.responsibility.trim()
      : !!values.reason.trim(),
  );
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || decide.isPending);

  return (
    <RecordPanel
      title={t(($) => $.reviewAssignmentRequest)}
      onClose={onClose}
      busy={decide.isPending}
    >
      <div className="mb-4 grid gap-1">
        <p className="m-0 font-medium">{requester}</p>
        <time className="text-sm text-muted-foreground" dateTime={request.workDate}>
          {request.workDate}
        </time>
        <p className="m-0 text-sm whitespace-pre-wrap wrap-break-word">{request.description}</p>
      </div>
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (ready) void form.handleSubmit();
        }}
      >
        <form.Field name="outcome">
          {(field) => (
            <FieldSelect
              label={t(($) => $.requestDecision)}
              value={field.state.value}
              options={[
                { value: 'assign', label: t(($) => $.approveAssignmentRequest) },
                { value: 'decline', label: t(($) => $.declineAssignmentRequest) },
              ]}
              onChange={field.handleChange}
              disabled={decide.isPending}
            />
          )}
        </form.Field>
        {outcome === 'assign' ? (
          <>
            <QueryContent state={catalogue} loading={t(($) => $.loadingProjects)}>
              {({ projects }) => (
                <form.Field name="projectId">
                  {(field) => (
                    <FieldSelect
                      label={t(($) => $.projectName)}
                      value={field.state.value}
                      options={projects
                        .filter((project) => !project.status || project.status === 'Active')
                        .map((project) => ({ value: project.id, label: project.name }))}
                      onChange={field.handleChange}
                      disabled={decide.isPending}
                    />
                  )}
                </form.Field>
              )}
            </QueryContent>
            <form.Field name="responsibility">
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.responsibility)}
                  maxLength={200}
                  disabled={decide.isPending}
                />
              )}
            </form.Field>
          </>
        ) : (
          <form.Field name="reason">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.declineReason)}
                rows={3}
                maxLength={500}
                disabled={decide.isPending}
              />
            )}
          </form.Field>
        )}
        <ErrorMessage error={decide.error} />
        <Button type="submit" disabled={!ready || decide.isPending}>
          {t(($) => $[outcome === 'assign' ? 'addAssignment' : 'declineAssignmentRequest'])}
        </Button>
      </form>
    </RecordPanel>
  );
}
