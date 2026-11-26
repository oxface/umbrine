import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { SaveTechnologyExperience, TechnologyExperience } from './api';

export function TechnologyExperienceForm({
  entry,
  save,
  pending,
  error,
  close,
}: {
  entry: TechnologyExperience | null;
  save: (body: SaveTechnologyExperience) => Promise<void>;
  pending: boolean;
  error: Error | null;
  close: () => void;
}) {
  const { t } = useTranslation('employee');
  const form = useForm({
    defaultValues: {
      technologies: entry?.technologies.join(', ') ?? '',
      deploymentContext: entry?.deploymentContext ?? '',
      provider: entry?.provider ?? '',
      activity: entry?.activity ?? '',
      lastUsedOn: entry?.lastUsedOn ?? '',
    },
    onSubmit: async ({ value }) => {
      const technologies = value.technologies
        .split(',')
        .map((term) => term.trim())
        .filter(Boolean);
      try {
        await save({
          ...value,
          technologies,
          deploymentContext: value.deploymentContext.trim() || null,
          provider: value.provider.trim() || null,
          expectedVersion: entry?.version ?? null,
        });
      } catch {
        // Preserve the editable fields for correction or retry.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || pending);

  return (
    <form
      aria-label={t(($) => $['technology.form'])}
      className="grid max-w-3xl gap-4 rounded-xl border border-border bg-card p-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (!pending) void form.handleSubmit();
      }}
    >
      <h2 className="m-0 text-lg font-semibold">
        {entry ? t(($) => $['technology.edit']) : t(($) => $['technology.add'])}
      </h2>
      <form.Field
        name="technologies"
        validators={{
          onSubmit: ({ value }) =>
            value.trim() ? undefined : t(($) => $['technology.termsRequired']),
        }}
      >
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['technology.terms'])}
            maxLength={650}
            disabled={pending}
          />
        )}
      </form.Field>
      <div className="grid min-w-0 gap-4 sm:grid-cols-2">
        <form.Field name="deploymentContext">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['technology.context'])}
              maxLength={80}
              disabled={pending}
            />
          )}
        </form.Field>
        <form.Field name="provider">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['technology.provider'])}
              maxLength={80}
              disabled={pending}
            />
          )}
        </form.Field>
      </div>
      <form.Field
        name="activity"
        validators={{
          onSubmit: ({ value }) =>
            value.trim() ? undefined : t(($) => $['technology.activityRequired']),
        }}
      >
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['technology.activity'])}
            maxLength={500}
            rows={3}
            disabled={pending}
          />
        )}
      </form.Field>
      <form.Field
        name="lastUsedOn"
        validators={{
          onSubmit: ({ value }) =>
            value.trim() ? undefined : t(($) => $['technology.dateRequired']),
        }}
      >
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['technology.lastUsed'])}
            type="date"
            disabled={pending}
          />
        )}
      </form.Field>
      <ErrorMessage error={error} />
      <div className="flex flex-wrap gap-2">
        <Button type="submit" disabled={pending}>
          {t(($) => $['technology.save'])}
        </Button>
        <Button type="button" variant="outline" disabled={pending} onClick={close}>
          {t(($) => $['technology.cancel'])}
        </Button>
      </div>
    </form>
  );
}
