import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CheckIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { experienceApi, experienceKey } from './api';

export function ExperiencePolicy({
  organizationSlug,
  userId,
  editable,
}: {
  organizationSlug: string;
  userId: string;
  editable: boolean;
}) {
  const { t } = useTranslation('experience');
  const query = useQuery({
    queryKey: [...experienceKey(userId, organizationSlug), 'policy'],
    queryFn: () => experienceApi.policy(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $.loading)}>
      {(policy) => (
        <PolicyForm
          key={policy?.revision ?? 0}
          organizationSlug={organizationSlug}
          userId={userId}
          editable={editable}
          policy={policy}
        />
      )}
    </QueryContent>
  );
}
function PolicyForm({
  organizationSlug,
  userId,
  editable,
  policy,
}: {
  organizationSlug: string;
  userId: string;
  editable: boolean;
  policy: Awaited<ReturnType<typeof experienceApi.policy>>;
}) {
  const { t } = useTranslation('experience');
  const client = useQueryClient();
  const form = useForm({
    defaultValues: {
      months: String(policy?.activeMonthsPerXp ?? 6),
      description: policy?.description ?? '',
    },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value);
      } catch {
        /* Retain the proposed policy after refusal. */
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const save = useMutation({
    mutationFn: (value: typeof values) =>
      experienceApi.applyPolicy(organizationSlug, {
        expectedRevision: policy?.revision ?? 0,
        activeMonthsPerXp: Number(value.months),
        description: value.description,
      }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: experienceKey(userId, organizationSlug) });
    },
    meta: { errorDisplay: 'inline' },
  });
  useUnsavedChanges(
    editable &&
      (save.isPending ||
        values.months !== String(policy?.activeMonthsPerXp ?? 6) ||
        values.description !== (policy?.description ?? '')),
  );
  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
        void form.handleSubmit();
      }}
      className="max-w-2xl space-y-5"
    >
      <p>{t(($) => $.policyHelp)}</p>
      {policy && (
        <p>
          {t(($) => $.appliedPolicy, {
            revision: policy.revision,
            months: policy.activeMonthsPerXp,
          })}
        </p>
      )}
      <fieldset disabled={!editable || save.isPending} className="space-y-4">
        <TextField
          type="number"
          min="0.0001"
          step="0.0001"
          label={t(($) => $.monthsPerXp)}
          value={values.months}
          onChange={(value) => form.setFieldValue('months', value)}
        />
        <TextField
          rows={5}
          label={t(($) => $.policyDescription)}
          value={values.description}
          onChange={(value) => form.setFieldValue('description', value)}
        />
      </fieldset>
      <ErrorMessage error={save.error} />
      {editable && (
        <Button
          type="submit"
          disabled={
            save.isPending ||
            !Number.isFinite(Number(values.months)) ||
            Number(values.months) <= 0 ||
            !values.description.trim()
          }
        >
          <CheckIcon aria-hidden="true" />
          {t(($) => $.applyPolicy)}
        </Button>
      )}
    </form>
  );
}
