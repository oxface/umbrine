import { useLayoutEffect, useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { replaceEqualDeep, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CheckIcon, RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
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
          key={`${userId}:${organizationSlug}`}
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
  policy: incomingPolicy,
}: {
  organizationSlug: string;
  userId: string;
  editable: boolean;
  policy: Awaited<ReturnType<typeof experienceApi.policy>>;
}) {
  const { t } = useTranslation('experience');
  const client = useQueryClient();
  const { t: common } = useTranslation('growth');
  const { confirm } = useUnsavedChangesController();
  const [policy, setPolicy] = useState(incomingPolicy);
  const fields = (value: typeof policy) => ({
    months: String(value?.activeMonthsPerXp ?? 6),
    description: value?.description ?? '',
  });
  const [replacement, setReplacement] = useState(() => fields(policy));
  const form = useForm({
    defaultValues: replacement,
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value);
      } catch {
        /* Retain the proposed policy after refusal. */
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const saved = fields(policy);
  const dirty = replaceEqualDeep(saved, values) !== saved;
  useLayoutEffect(() => {
    form.reset(replacement);
  }, [form, replacement]);
  const refresh = useRefreshPhase();
  const save = useMutation({
    mutationFn: (value: typeof values) =>
      experienceApi.applyPolicy(organizationSlug, {
        expectedRevision: policy?.revision ?? 0,
        activeMonthsPerXp: Number(value.months),
        description: value.description,
      }),
    onMutate: refresh.newRun,
    onSuccess: async (result, snapshot, run) => {
      setPolicy(result);
      if (replaceEqualDeep(snapshot, form.state.values) === snapshot)
        setReplacement(fields(result));
      client.setQueryData([...experienceKey(userId, organizationSlug), 'policy'], result);
      refresh.enter(run);

      await client.invalidateQueries({ queryKey: experienceKey(userId, organizationSlug) });
    },
    meta: { errorDisplay: 'inline' },
  });
  const reload = useMutation({
    mutationFn: () => experienceApi.policy(organizationSlug),
    onSuccess: (result) => {
      setPolicy(result);
      setReplacement(fields(result));
      client.setQueryData([...experienceKey(userId, organizationSlug), 'policy'], result);
      save.reset();
    },
    meta: { errorDisplay: 'inline' },
  });
  const pending = save.isPending || reload.isPending;
  const error = save.error ?? reload.error;
  if (
    incomingPolicy !== policy &&
    BigInt(incomingPolicy?.revision ?? 0) >= BigInt(policy?.revision ?? 0) &&
    !dirty &&
    !pending &&
    !error
  ) {
    setPolicy(incomingPolicy);
    setReplacement(fields(incomingPolicy));
  }
  useUnsavedChanges(
    editable && (dirty || (save.isPending && !refresh.isActive(save)) || reload.isPending),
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
      <fieldset disabled={!editable || pending} className="space-y-4">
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
      <ErrorMessage error={error} />
      {error && (
        <Button
          type="button"
          variant="outline"
          disabled={pending}
          onClick={async () => {
            if (await confirm()) reload.mutate();
          }}
        >
          <RefreshCwIcon aria-hidden="true" />
          {common(($) => $.reload)}
        </Button>
      )}
      {editable && (
        <Button
          type="submit"
          disabled={
            pending ||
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
