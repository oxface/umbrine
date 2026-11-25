import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import {
  DepartureReasonField,
  type DepartureReason,
} from '../people/employment/DepartureReasonField';
import {
  checklistPresetApi,
  type ChecklistProcess,
  type ChecklistPreset,
  type SaveChecklistPreset,
} from './api';

export function ChecklistPresets({
  organizationSlug,
  process = 'onboarding',
}: {
  organizationSlug: string;
  process?: ChecklistProcess;
}) {
  const { t } = useTranslation('personnel');
  const { t: common } = useTranslation('common');
  const { user } = useAccount();
  const client = useQueryClient();
  const queryKey = ['checklist-presets', process, user.id, organizationSlug];
  const query = useQuery({
    queryKey,
    queryFn: checklistPresetApi(organizationSlug, process).read,
    retry: false,
    meta: { errorDisplay: 'inline' },
  });
  const [editor, setEditor] = useState<ChecklistPreset | 'new'>();
  const [saved, setSaved] = useState(false);
  const edit = (next: ChecklistPreset | 'new') => {
    setSaved(false);
    setEditor(next);
  };
  return (
    <PageLayout>
      <header className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="m-0">{t(($) => $[`${process}.presets`])}</h1>
        {query.isSuccess && (
          <div className="flex flex-wrap items-center gap-2">
            {saved && <SaveStatus state="saved" label={common(($) => $['activity.saved'])} />}
            <Button onClick={() => edit('new')}>{t(($) => $[`${process}.newPreset`])}</Button>
          </div>
        )}
      </header>
      <QueryContent state={query} loading={t(($) => $[`${process}.loading`])}>
        {(presets) => (
          <div className="grid gap-3">
            {presets.length === 0 && (
              <p className="m-0 text-sm">{t(($) => $[`${process}.noPresets`])}</p>
            )}
            {presets.map((preset) => {
              const reason = preset.departureReason;
              return (
                <Card size="sm" key={preset.id}>
                  <CardHeader className="flex flex-wrap items-center justify-between gap-3">
                    <div className="grid gap-1">
                      <h2 className="m-0 text-base font-semibold">{preset.name}</h2>
                      {reason && (
                        <p className="m-0 text-sm text-muted-foreground">
                          {t(($) => $[`employment.departure.${reason}`])}
                        </p>
                      )}
                    </div>
                    <Button size="sm" variant="outline" onClick={() => edit(preset)}>
                      {t(($) => $[`${process}.editPreset`])}
                    </Button>
                  </CardHeader>
                  <CardContent>
                    <ul className="m-0 grid gap-1 p-0 text-sm">
                      {preset.activities.map((activity, position) => (
                        <li key={position}>{activity.title}</li>
                      ))}
                    </ul>
                  </CardContent>
                </Card>
              );
            })}
            {editor && (
              <ChecklistPresetEditor
                organizationSlug={organizationSlug}
                process={process}
                preset={editor === 'new' ? undefined : editor}
                onClose={() => setEditor(undefined)}
                onSaved={async () => {
                  setEditor(undefined);
                  setSaved(true);
                  await client.invalidateQueries({ queryKey });
                }}
              />
            )}
          </div>
        )}
      </QueryContent>
    </PageLayout>
  );
}

type Activity = SaveChecklistPreset['activities'][number];
type Row = Omit<Activity, 'workingDayOffset'> & { key: string; offset: string };

function ChecklistPresetEditor({
  organizationSlug,
  process,
  preset,
  onClose,
  onSaved,
}: {
  organizationSlug: string;
  process: ChecklistProcess;
  preset?: ChecklistPreset;
  onClose: () => void;
  onSaved: () => Promise<void>;
}) {
  const { t } = useTranslation('personnel');
  const api = checklistPresetApi(organizationSlug, process);
  const save = useMutation({
    mutationFn: (body: SaveChecklistPreset) =>
      preset ? api.revise(preset.id, body) : api.create(body),
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: {
      name: preset?.name ?? '',
      departureReason: (preset?.departureReason ?? null) as DepartureReason | null,
      activities: preset?.activities.map(({ title, kind, workingDayOffset }, index): Row => ({
        key: String(index),
        title,
        kind,
        offset: String(workingDayOffset),
      })) ?? [{ key: '0', title: '', kind: 'External', offset: '0' } as Row],
    },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync({
          name: value.name,
          activities: value.activities.map(({ title, kind, offset }) => ({
            title,
            kind,
            workingDayOffset: Number(offset),
          })),
          expectedVersion: preset?.version ?? 0,
          departureReason: value.departureReason,
        });
      } catch {
        // Keep edited preset fields available.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const { name, activities, departureReason } = useSelector(form.store, (state) => state.values);
  const valid =
    name.trim() &&
    activities.length > 0 &&
    activities.every(
      ({ title, offset }) =>
        title.trim() &&
        offset !== '' &&
        Number.isInteger(Number(offset)) &&
        Math.abs(Number(offset)) <= 90,
    );
  useUnsavedChanges(dirty || save.isPending);

  const update = (key: string, change: Partial<Row>) =>
    form.setFieldValue('activities', (rows) =>
      rows.map((activity) => (activity.key === key ? { ...activity, ...change } : activity)),
    );
  return (
    <RecordPanel
      title={t(($) => $[`${process}.${preset ? 'editPreset' : 'newPreset'}`])}
      onClose={onClose}
      busy={save.isPending}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (valid && dirty && !save.isPending) void form.handleSubmit();
        }}
      >
        <fieldset disabled={save.isPending} className="grid gap-4">
          <TextField
            label={t(($) => $['onboarding.presetName'])}
            value={name}
            maxLength={120}
            onChange={(next) => form.setFieldValue('name', next)}
          />
          {process === 'offboarding' && (
            <DepartureReasonField
              value={departureReason}
              onChange={(next) => form.setFieldValue('departureReason', next)}
              general
              disabled={save.isPending}
            />
          )}
          {activities.map((row) => (
            <div key={row.key} className="grid gap-3 rounded-lg border border-border p-4">
              <TextField
                label={t(($) => $['onboarding.activity'])}
                value={row.title}
                maxLength={160}
                onChange={(title) => update(row.key, { title })}
              />
              <div className="grid items-end gap-3 sm:grid-cols-2">
                {process === 'onboarding' && (
                  <FieldSelect
                    label={t(($) => $['onboarding.completion'])}
                    value={row.kind}
                    options={[
                      { value: 'External', label: t(($) => $['onboarding.kind.External']) },
                      {
                        value: 'DirectManager',
                        label: t(($) => $['onboarding.kind.DirectManager']),
                      },
                    ]}
                    onChange={(kind) => {
                      if (kind === 'External' || kind === 'DirectManager')
                        update(row.key, { kind });
                    }}
                  />
                )}
                <TextField
                  label={t(($) => $[`${process}.workingDayOffset`])}
                  type="number"
                  value={row.offset}
                  min="-90"
                  max="90"
                  onChange={(offset) => update(row.key, { offset })}
                />
              </div>
              <Button
                type="button"
                variant="ghost"
                size="sm"
                className="w-fit"
                onClick={() =>
                  form.setFieldValue('activities', (rows) =>
                    rows.filter((item) => item.key !== row.key),
                  )
                }
              >
                {t(($) => $['onboarding.removeActivity'])}
              </Button>
            </div>
          ))}
          <Button
            type="button"
            variant="outline"
            className="w-fit"
            disabled={activities.length >= 30}
            onClick={() =>
              form.setFieldValue('activities', (rows) => [
                ...rows,
                {
                  key: crypto.randomUUID(),
                  title: '',
                  kind: 'External',
                  offset: '0',
                },
              ])
            }
          >
            {t(($) => $['onboarding.addActivity'])}
          </Button>
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $[`${process}.offsetHelp`])}
          </p>
        </fieldset>
        <ErrorMessage error={save.error} />
        <Button type="submit" className="w-fit" disabled={!valid || !dirty || save.isPending}>
          {t(($) => $['onboarding.savePreset'])}
        </Button>
      </form>
    </RecordPanel>
  );
}
