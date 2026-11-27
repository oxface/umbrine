import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { ProjectTeam } from '../teams/api';
import { useTeam } from '../teams/useTeams';
import { candidateOptions } from './candidate-options';
import { useAssignTeamMembers } from './useProjectAssignments';

export function NewTeamAssignments({
  organizationSlug,
  projectId,
  teams,
  onClose,
  onCreated,
}: {
  organizationSlug: string;
  projectId: string;
  teams: ProjectTeam[];
  onClose: () => void;
  onCreated: () => void;
}) {
  const { t } = useTranslation('projects');
  const assign = useAssignTeamMembers(organizationSlug, projectId);
  const form = useForm({
    defaultValues: {
      teamId: teams.length === 1 ? teams[0].id : '',
      personIds: [] as string[],
      responsibility: '',
      startsOn: '',
      endsOn: '',
    },
    onSubmit: async ({ value }) => {
      if (!value.personIds.length || assign.isPending) return;
      try {
        await assign.mutateAsync({
          ...value,
          responsibility: value.responsibility.trim(),
          endsOn: value.endsOn || null,
        });
        form.reset();
        onCreated();
      } catch {
        // Retain the selections and shared assignment details.
      }
    },
  });
  const teamId = useSelector(form.store, (state) => state.values.teamId);
  const selectedCount = useSelector(form.store, (state) => state.values.personIds.length);
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const team = useTeam(organizationSlug, teamId, !!teamId);
  useUnsavedChanges(dirty || assign.isPending);

  return (
    <RecordPanel title={t(($) => $.assignTeamMembers)} onClose={onClose} busy={assign.isPending}>
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <form.Field name="teamId">
          {(field) => (
            <FieldSelect
              label={t(($) => $.teamName)}
              value={field.state.value}
              options={teams.map((entry) => ({ value: entry.id, label: entry.name }))}
              onChange={(id) => {
                field.handleChange(id);
                form.setFieldValue('personIds', []);
              }}
              disabled={assign.isPending}
            />
          )}
        </form.Field>
        {teamId && (
          <QueryContent state={team} loading={t(($) => $.loadingTeams)}>
            {(entry) => {
              const people = candidateOptions(
                entry.members
                  .filter((member) => member.displayName != null && member.slug != null)
                  .map(({ id, displayName, slug }) => ({
                    id,
                    displayName: displayName!,
                    slug: slug!,
                  })),
                ({ displayName, slug }) =>
                  t(($) => $.personWithAddress, { person: displayName, address: slug }),
              );
              return (
                <form.Field name="personIds">
                  {(field) => (
                    <fieldset className="grid gap-2 rounded-lg border border-border p-3">
                      <legend className="px-1 text-sm font-medium">
                        {t(($) => $.teamMembers)}
                      </legend>
                      {people.length ? (
                        <div className="grid max-h-56 gap-1 overflow-y-auto">
                          {people.map((person) => (
                            <label
                              key={person.value}
                              className="flex min-h-8 items-center gap-2 text-sm"
                            >
                              <Checkbox
                                checked={field.state.value.includes(person.value)}
                                disabled={assign.isPending}
                                onCheckedChange={(checked) =>
                                  field.handleChange(
                                    checked
                                      ? [...field.state.value, person.value]
                                      : field.state.value.filter((id) => id !== person.value),
                                  )
                                }
                              />
                              {person.label}
                            </label>
                          ))}
                        </div>
                      ) : (
                        <p className="m-0 text-sm text-muted-foreground">
                          {t(($) => $.noTeamMembers)}
                        </p>
                      )}
                    </fieldset>
                  )}
                </form.Field>
              );
            }}
          </QueryContent>
        )}
        <form.Field
          name="responsibility"
          validators={{
            onSubmit: ({ value }) =>
              value.trim() ? undefined : t(($) => $.requiredResponsibility),
          }}
        >
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $.responsibility)}
              maxLength={200}
              disabled={assign.isPending}
            />
          )}
        </form.Field>
        <div className="grid items-start gap-4 sm:grid-cols-2">
          <form.Field
            name="startsOn"
            validators={{
              onSubmit: ({ value }) => (value ? undefined : t(($) => $.requiredStartDate)),
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.startDate)}
                type="date"
                disabled={assign.isPending}
              />
            )}
          </form.Field>
          <form.Field
            name="endsOn"
            validators={{
              onSubmit: ({ value, fieldApi }) =>
                value && value < fieldApi.form.state.values.startsOn
                  ? t(($) => $.invalidEndDate)
                  : undefined,
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.endDate)}
                description={t(($) => $.optionalEndDate)}
                type="date"
                disabled={assign.isPending}
              />
            )}
          </form.Field>
        </div>
        <ErrorMessage error={assign.error} />
        <Button type="submit" disabled={!selectedCount || assign.isPending}>
          {t(($) => $.addTeamAssignments, { count: selectedCount })}
        </Button>
      </form>
    </RecordPanel>
  );
}
