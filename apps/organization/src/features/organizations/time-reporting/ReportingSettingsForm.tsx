import { useForm, useSelector } from '@tanstack/react-form';
import { SaveIcon, Trash2Icon } from 'lucide-react';
import { useLayoutEffect } from 'react';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader, CardTitle } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { absenceCategories, AbsenceMappingFields, type Mapping } from './AbsenceMappingFields';
import { ReportingDeadlineSettings } from './ReportingDeadlineSettings';
import { deadlineFields, deadlineRules } from './reporting-deadlines';
import type { ReportingSettings, ReportingSettingsWorkspace } from './api';
import type { useReportingSettings } from './useReportingSettings';

function formValues(settings: ReportingSettings) {
  return {
    version: settings.version,
    deadlines: deadlineFields(settings.deadlines),
    defaultWeeklyHours: String(settings.defaultWeeklyHours),
    personalTargets: settings.personalTargets.map((target) => ({
      personId: target.personId,
      weeklyHours: String(target.weeklyHours),
    })),
    mappings: absenceCategories.map(
      (category): Mapping =>
        settings.mappings.find((mapping) => mapping.category === category.id) ?? {
          category: category.id,
          projectId: '',
          articleId: '',
        },
    ),
  };
}

function validHours(text: string) {
  const hours = Number(text);
  return (
    text.trim() !== '' && hours >= 0 && hours <= 168 && Math.round(hours * 100) / 100 === hours
  );
}

export function ReportingSettingsForm({
  organizationSlug,
  workspace,
  save,
  reload,
}: {
  organizationSlug: string;
  workspace: ReportingSettingsWorkspace;
  save: ReturnType<typeof useReportingSettings>['save'];
  reload: ReturnType<typeof useReportingSettings>['reload'];
}) {
  const { t } = useTranslation('timeReporting');
  const { settings, people, internalProjects, timeZoneId } = workspace;
  const busy = save.isPending || reload.isPending;
  const conflict = save.error instanceof ApiError && save.error.status === 409;
  const form = useForm({
    defaultValues: formValues(settings),
    validators: {
      onSubmit: ({ value }) => {
        if (
          !validHours(value.defaultWeeklyHours) ||
          value.personalTargets.some((item) => !validHours(item.weeklyHours))
        )
          return t(($) => $.targetHoursInvalid);
        if (value.mappings.some((mapping) => mapping.projectId && !mapping.articleId))
          return t(($) => $.mappingArticleRequired);
        if (!deadlineRules(value.deadlines)) return t(($) => $.deadlinesInvalid);
        return undefined;
      },
    },
    onSubmit: async ({ value }) => {
      try {
        const saved = await save.mutateAsync({
          defaultWeeklyHours: Number(value.defaultWeeklyHours),
          personalTargets: value.personalTargets.map((item) => ({
            personId: item.personId,
            weeklyHours: Number(item.weeklyHours),
          })),
          mappings: value.mappings.filter((mapping) => mapping.projectId),
          expectedVersion: value.version,
          deadlines: deadlineRules(value.deadlines),
        });
        form.reset(formValues(saved));
      } catch {
        // Retain input while the mutation presents the refusal.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const validation = useSelector(form.store, (state) => state.errorMap.onSubmit);
  useUnsavedChanges(busy || dirty);
  useLayoutEffect(() => {
    if (!busy && !dirty && !save.error) form.reset(formValues(settings));
  }, [busy, dirty, form, save.error, settings]);

  return (
    <form
      className="space-y-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (!busy && dirty && !conflict) void form.handleSubmit();
      }}
    >
      <div className="grid items-start gap-4 lg:grid-cols-2">
        <Card size="sm">
          <CardHeader>
            <CardTitle>{t(($) => $.weeklyTargets)}</CardTitle>
          </CardHeader>
          <CardContent className="space-y-4">
            <form.Field name="defaultWeeklyHours">
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.defaultWeeklyHours)}
                  type="number"
                  min="0"
                  max="168"
                  step="0.01"
                  disabled={busy}
                />
              )}
            </form.Field>
            <form.Field name="personalTargets" mode="array">
              {(field) => {
                const overrides = field.state.value;
                const options = people
                  .filter((person) => !overrides.some((target) => target.personId === person.id))
                  .map((person) => ({ value: person.id, label: person.name }));
                return (
                  <div className="space-y-3">
                    {overrides.map((target, index) => {
                      const name =
                        people.find((person) => person.id === target.personId)?.name ??
                        target.personId;
                      return (
                        <div key={target.personId} className="flex items-end gap-2">
                          <div className="min-w-0 flex-1">
                            <form.Field name={`personalTargets[${index}].weeklyHours`}>
                              {(hours) => (
                                <FormTextField
                                  field={hours}
                                  label={t(($) => $.weeklyHoursFor, { person: name })}
                                  type="number"
                                  min="0"
                                  max="168"
                                  step="0.01"
                                  disabled={busy}
                                />
                              )}
                            </form.Field>
                          </div>
                          <Button
                            type="button"
                            variant="outline"
                            size="icon"
                            aria-label={t(($) => $.removeTargetOverride, { person: name })}
                            disabled={busy}
                            onClick={() => field.removeValue(index)}
                          >
                            <Trash2Icon aria-hidden="true" />
                          </Button>
                        </div>
                      );
                    })}
                    {options.length > 0 && (
                      <FieldSelect
                        label={t(($) => $.addTargetOverride)}
                        value=""
                        options={options}
                        disabled={busy}
                        onChange={(personId) =>
                          field.pushValue({
                            personId,
                            weeklyHours: form.getFieldValue('defaultWeeklyHours'),
                          })
                        }
                      />
                    )}
                  </div>
                );
              }}
            </form.Field>
          </CardContent>
        </Card>
        <Card size="sm">
          <CardHeader>
            <CardTitle>{t(($) => $.absenceMappings)}</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            {!internalProjects.some((project) => project.articles.length > 0) && (
              <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noMappingProjects)}</p>
            )}
            <form.Field name="mappings">
              {(field) =>
                absenceCategories.map((category, index) => (
                  <AbsenceMappingFields
                    key={category.id}
                    label={t(($) => $[category.label])}
                    mapping={field.state.value[index]!}
                    projects={internalProjects}
                    disabled={busy}
                    onChange={(mapping) =>
                      field.handleChange(
                        field.state.value.map((value) =>
                          value.category === category.id ? mapping : value,
                        ),
                      )
                    }
                  />
                ))
              }
            </form.Field>
          </CardContent>
        </Card>
      </div>
      <form.Field name="deadlines">
        {(field) => (
          <ReportingDeadlineSettings
            organizationSlug={organizationSlug}
            timeZoneId={timeZoneId}
            value={field.state.value}
            onChange={field.handleChange}
            disabled={busy}
          />
        )}
      </form.Field>
      {validation && (
        <p role="alert" className="m-0 text-sm text-destructive">
          {validation}
        </p>
      )}
      <ErrorMessage error={save.error ?? reload.error} />
      <div className="flex flex-wrap items-center gap-3">
        <Button type="submit" disabled={busy || !dirty || conflict}>
          <SaveIcon aria-hidden="true" />
          {t(($) => $.saveReportingSettings)}
        </Button>
        {save.isSuccess && !dirty && (
          <SaveStatus state="saved" label={t(($) => $.reportingSettingsSaved)} />
        )}
        {conflict && (
          <Button
            type="button"
            variant="outline"
            disabled={busy}
            onClick={async () => {
              try {
                const latest = await reload.mutateAsync();
                form.reset(formValues(latest.settings));
                save.reset();
              } catch {
                // Retain the form until the latest settings load.
              }
            }}
          >
            {t(($) => $.reloadReportingSettings)}
          </Button>
        )}
      </div>
    </form>
  );
}
