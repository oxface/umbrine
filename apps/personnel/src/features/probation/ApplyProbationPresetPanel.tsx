import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery } from '@tanstack/react-query';
import { ClipboardCheckIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { ProbationPlanSnapshot } from './ProbationCaseHistory';
import { probationApi, type CaseDetail } from './api';
import { useProbationMembers, useProbationQueries } from './useProbationQueries';

export type ProbationEmployment = { personSlug: string; periodId: string; startOn: string };

export function ApplyProbationPresetPanel({
  organizationSlug,
  handoff,
  onCreated,
  onClose,
}: {
  organizationSlug: string;
  handoff?: ProbationEmployment;
  onCreated: (data: CaseDetail) => void;
  onClose: () => void;
}) {
  const { t } = useTranslation('personnel');
  const { root, presets: presetsKey } = useProbationQueries(organizationSlug);
  const subjects = useQuery({
    queryKey: [...root, 'subjects'],
    queryFn: () => probationApi.subjects(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const presets = useQuery({
    queryKey: presetsKey,
    queryFn: () => probationApi.presets(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const members = useProbationMembers(organizationSlug);
  const create = useMutation({
    mutationFn: (body: Parameters<typeof probationApi.applyPreset>[1]) =>
      probationApi.applyPreset(organizationSlug, body),
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: {
      personSlug: handoff?.personSlug ?? '',
      presetId: '',
      startOn: handoff?.startOn ?? '',
      mentorUserId: '',
    },
    onSubmit: async ({ value }) => {
      const preset = presets.data?.find(({ id }) => id === value.presetId);
      if (!preset) return;
      try {
        const data = await create.mutateAsync({
          ...value,
          expectedPresetVersion: preset.version,
          employmentPeriodId: handoff?.periodId ?? null,
          mentorUserId: value.mentorUserId || null,
        });
        form.reset();
        onCreated(data);
      } catch {
        if (create.error && 'status' in create.error && create.error.status === 409)
          void presets.refetch();
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => state.isDirty);
  const preset = presets.data?.find(({ id }) => id === values.presetId);
  useUnsavedChanges(dirty || create.isPending);
  const choose = { value: '', label: t(($) => $['probation.choose']) };

  return (
    <RecordPanel title={t(($) => $['probation.newCase'])} onClose={onClose} busy={create.isPending}>
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <fieldset disabled={create.isPending} className="space-y-4">
          <FieldSelect
            label={t(($) => $['probation.employee'])}
            value={values.personSlug}
            options={[
              choose,
              ...(subjects.data ?? []).map(({ slug, name }) => ({ value: slug, label: name })),
            ]}
            loading={subjects.isFetching}
            error={subjects.error}
            onRetry={() => void subjects.refetch()}
            disabled={!!handoff}
            onChange={(slug) => form.setFieldValue('personSlug', slug)}
          />
          <FieldSelect
            label={t(($) => $['probation.preset'])}
            value={values.presetId}
            options={[
              choose,
              ...(presets.data ?? []).map(({ id, settings }) => ({
                value: id,
                label: settings.name,
              })),
            ]}
            loading={presets.isFetching}
            error={presets.error}
            onRetry={() => void presets.refetch()}
            onChange={(id) => form.setFieldValue('presetId', id)}
          />
          {presets.data?.length === 0 && <p>{t(($) => $['probation.noPresets'])}</p>}
          {preset && (
            <div className="rounded-lg bg-muted/50 p-3 text-sm">
              <p className="m-0 font-medium">
                {t(($) => $['probation.presetRevision'], {
                  name: preset.settings.name,
                  version: preset.version,
                })}
              </p>
              <p className="m-0 pt-2">
                {t(($) => $['probation.duration'])} · {preset.settings.durationDays}
              </p>
              <ProbationPlanSnapshot plan={preset.settings.plan} />
            </div>
          )}
          <TextField
            label={t(($) => $['probation.start'])}
            type="date"
            value={values.startOn}
            disabled={!!handoff}
            onChange={(date) => form.setFieldValue('startOn', date)}
          />
          <FieldSelect
            label={t(($) => $['probation.mentor'])}
            value={values.mentorUserId}
            options={[
              { value: '', label: t(($) => $['probation.unassigned']) },
              ...(members.data ?? []).map(({ userId, name }) => ({ value: userId, label: name })),
            ]}
            loading={members.isFetching}
            error={members.error}
            onRetry={() => void members.refetch()}
            onChange={(id) => form.setFieldValue('mentorUserId', id)}
          />
        </fieldset>
        <ErrorMessage error={create.error} />
        <Button
          type="submit"
          disabled={create.isPending || !values.personSlug || !preset || !values.startOn}
        >
          <ClipboardCheckIcon aria-hidden="true" />
          {t(($) => $['probation.usePreset'])}
        </Button>
      </form>
    </RecordPanel>
  );
}
