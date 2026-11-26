import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { teamsApi, type ProjectTeam } from './api';
import { useTeamMutation } from './useTeams';

export function TeamNameEditor({
  organizationSlug,
  team,
  onClose,
  onSaved,
}: {
  organizationSlug: string;
  team?: ProjectTeam;
  onClose: () => void;
  onSaved: (team: ProjectTeam) => void;
}) {
  const { t } = useTranslation('projects');
  const save = useTeamMutation(organizationSlug, (name) =>
    team
      ? teamsApi.rename(organizationSlug, team.id, name, team.name)
      : teamsApi.create(organizationSlug, name),
  );
  const form = useForm({
    defaultValues: { name: team?.name ?? '' },
    onSubmit: async ({ value }) => {
      try {
        const saved = await save.mutateAsync(value.name.trim());
        form.reset();
        onSaved(saved);
      } catch {
        // The inline error stays beside the entered name.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || save.isPending);

  return (
    <RecordPanel
      title={t(($) => $[team ? 'renameTeam' : 'newTeam'])}
      busy={save.isPending}
      onClose={onClose}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (dirty && !save.isPending) void form.handleSubmit();
        }}
      >
        <form.Field
          name="name"
          validators={{
            onSubmit: ({ value }) => (value.trim() ? undefined : t(($) => $.requiredName)),
          }}
        >
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $.teamName)}
              maxLength={200}
              disabled={save.isPending}
            />
          )}
        </form.Field>
        <ErrorMessage error={save.error} />
        <Button type="submit" className="w-fit" disabled={!dirty || save.isPending}>
          {t(($) => $[team ? 'saveTeamName' : 'createTeam'])}
        </Button>
      </form>
    </RecordPanel>
  );
}
