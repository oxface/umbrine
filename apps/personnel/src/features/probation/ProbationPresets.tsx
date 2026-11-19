import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery } from '@tanstack/react-query';
import { PlusIcon, SaveIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { usePersonnelPermissions } from '../people/usePersonnelPermissions';
import { probationApi, type Preset, type PresetSettings } from './api';
import { ProbationPlanFields } from './ProbationPlanFields';
import { useProbationQueries } from './useProbationQueries';

export function ProbationPresets({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('personnel');
  const { presets } = useProbationQueries(organizationSlug);
  const { query: permissions } = usePersonnelPermissions(organizationSlug);
  const canMaintain =
    !permissions.error && permissions.data?.includes('personnel.probation.maintain-presets');
  const [editing, setEditing] = useState<Preset | 'new' | null>(null);
  const query = useQuery({
    queryKey: presets,
    queryFn: () => probationApi.presets(organizationSlug),
    enabled: Boolean(canMaintain),
    meta: { errorDisplay: 'inline' },
  });

  return (
    <div className="space-y-6">
      <Link to="/organizations/$organizationSlug/probation" params={{ organizationSlug }}>
        {t(($) => $['probation.back'])}
      </Link>
      <header className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="m-0">{t(($) => $['probation.presets'])}</h1>
        {canMaintain && (
          <Button onClick={() => setEditing('new')}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $['probation.newPreset'])}
          </Button>
        )}
      </header>
      <QueryContent state={permissions} loading={t(($) => $['probation.loading'])}>
        {() =>
          canMaintain ? (
            <QueryContent state={query} loading={t(($) => $['probation.loading'])}>
              {(items) =>
                items.length ? (
                  <ul className="divide-y divide-border rounded-lg border border-border">
                    {items.map((item) => (
                      <li key={item.id} className="flex items-center justify-between gap-3 p-4">
                        <span>
                          {t(($) => $['probation.presetRevision'], {
                            name: item.settings.name,
                            version: item.version,
                          })}
                        </span>
                        <Button variant="outline" onClick={() => setEditing(item)}>
                          {t(($) => $['probation.editPreset'])}
                        </Button>
                      </li>
                    ))}
                  </ul>
                ) : (
                  <p>{t(($) => $['probation.noPresets'])}</p>
                )
              }
            </QueryContent>
          ) : (
            <p>{t(($) => $['probation.presetsUnavailable'])}</p>
          )
        }
      </QueryContent>
      {editing && canMaintain && (
        <PresetEditor
          key={editing === 'new' ? 'new' : editing.id}
          organizationSlug={organizationSlug}
          preset={editing === 'new' ? undefined : editing}
          onClose={() => setEditing(null)}
        />
      )}
    </div>
  );
}

function PresetEditor({
  organizationSlug,
  preset,
  onClose,
}: {
  organizationSlug: string;
  preset?: Preset;
  onClose: () => void;
}) {
  const { t } = useTranslation('personnel');
  const { refreshPresets } = useProbationQueries(organizationSlug);
  const save = useMutation({
    mutationFn: (settings: PresetSettings) =>
      preset
        ? probationApi.savePreset(organizationSlug, preset.id, {
            settings,
            expectedVersion: preset.version,
          })
        : probationApi.createPreset(organizationSlug, settings),
    onError: () => refreshPresets(),
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues:
      preset?.settings ??
      ({
        name: '',
        durationDays: 90,
        plan: {
          expectations: '',
          checkIns: [],
          review: {
            preparationLeadDays: 14,
            dueOffsetDays: 0,
            scope: 'ManualFull',
            profileSlug: null,
            profileRevision: null,
            stages: [
              { name: t(($) => $['probation.selfStage']), role: 'Employee' },
              { name: t(($) => $['probation.mentorStage']), role: 'Mentor' },
            ],
          },
        },
      } satisfies PresetSettings),
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value);
        await refreshPresets();
        onClose();
      } catch {
        // Retain the entered settings and show the mutation error.
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => state.isDirty);
  useUnsavedChanges(dirty || save.isPending);

  return (
    <RecordPanel
      title={t(($) => $[preset ? 'probation.editPreset' : 'probation.newPreset'])}
      onClose={onClose}
      busy={save.isPending}
    >
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <fieldset className="space-y-4" disabled={save.isPending}>
          <TextField
            label={t(($) => $['probation.presetName'])}
            value={values.name}
            maxLength={160}
            onChange={(name) => form.setFieldValue('name', name)}
          />
          <TextField
            label={t(($) => $['probation.duration'])}
            type="number"
            min="1"
            max="730"
            value={String(values.durationDays)}
            onChange={(days) => form.setFieldValue('durationDays', Number(days))}
          />
          <ProbationPlanFields
            organizationSlug={organizationSlug}
            plan={values.plan}
            duration={Number(values.durationDays)}
            onChange={(plan) => form.setFieldValue('plan', plan)}
          />
        </fieldset>
        <ErrorMessage error={save.error} />
        <Button
          type="submit"
          disabled={save.isPending || !values.name.trim() || !values.plan.expectations.trim()}
        >
          <SaveIcon aria-hidden="true" />
          {t(($) => $['probation.save'])}
        </Button>
      </form>
    </RecordPanel>
  );
}
