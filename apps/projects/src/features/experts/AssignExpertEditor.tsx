import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useProjectCatalogue } from '../projects/useProjectCatalogue';
import { expertsApi, type ExpertInvitation } from './api';
import { useExpertRequestMutation } from './useExpertRequests';

export function AssignExpertEditor({
  organizationSlug,
  requestId,
  invitation,
  onClose,
}: {
  organizationSlug: string;
  requestId: string;
  invitation: ExpertInvitation;
  onClose: () => void;
}) {
  const { t } = useTranslation('projects');
  const catalogue = useProjectCatalogue(organizationSlug);
  const activeProjects = (catalogue.data?.projects ?? []).filter(
    (project) => !project.status || project.status === 'Active',
  );
  const save = useExpertRequestMutation(organizationSlug, (projectId: string) =>
    expertsApi.assign(organizationSlug, requestId, invitation.id, projectId),
  );
  const form = useForm({
    defaultValues: { projectId: '' },
    onSubmit: async ({ value }) => {
      if (!activeProjects.some((project) => project.id === value.projectId)) return;
      try {
        await save.mutateAsync(value.projectId);
        form.reset();
        onClose();
      } catch {
        // Keep the chosen project beside the error.
      }
    },
  });
  const projectId = useSelector(form.store, (state) => state.values.projectId);
  useUnsavedChanges(Boolean(projectId) || save.isPending);

  return (
    <RecordPanel
      title={t(($) => $.assignNamedExpert, { name: invitation.displayName })}
      description={t(($) => $.assignExpertHelp)}
      busy={save.isPending}
      onClose={onClose}
    >
      <QueryContent state={catalogue} loading={t(($) => $.loadingProjects)}>
        {() =>
          activeProjects.length === 0 ? (
            <p>{t(($) => $.noProjectsForExpert)}</p>
          ) : (
            <form
              className="grid gap-4"
              onSubmit={(event) => {
                event.preventDefault();
                if (!save.isPending) void form.handleSubmit();
              }}
            >
              <form.Field name="projectId">
                {(field) => (
                  <FieldSelect
                    label={t(($) => $.projectName)}
                    options={activeProjects.map((project) => ({
                      value: project.id,
                      label: project.name,
                    }))}
                    value={field.state.value}
                    onChange={field.handleChange}
                    disabled={save.isPending}
                  />
                )}
              </form.Field>
              <ErrorMessage error={save.error} />
              <Button type="submit" className="w-fit" disabled={!projectId || save.isPending}>
                {t(($) => $.createExpertAssignment)}
              </Button>
            </form>
          )
        }
      </QueryContent>
    </RecordPanel>
  );
}
