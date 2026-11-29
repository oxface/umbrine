import { useForm, useSelector } from '@tanstack/react-form';
import { RefreshCwIcon, SaveIcon } from 'lucide-react';
import { useId, useLayoutEffect } from 'react';
import { ApiError } from '@umbrine/api-client';
import { formatNumber, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader, CardTitle } from '@umbrine/ui/components/card';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import { useInferenceAllowance, type InferenceAllowance } from './useInferenceAllowance';

export function InferenceAllowancePanel({
  organizationSlug,
  visible,
}: {
  organizationSlug: string;
  visible: boolean;
}) {
  const { t } = useTranslation('organization');
  const state = useInferenceAllowance(organizationSlug, visible);
  return (
    <QueryContent state={state.query} loading={t(($) => $['inference.loading'])}>
      {(current) => (
        <Card>
          <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
            <CardTitle>{t(($) => $['inference.title'])}</CardTitle>
            <Badge variant={current.isAvailable ? 'secondary' : 'outline'}>
              {t(($) => $[current.isAvailable ? 'inference.available' : 'inference.unavailable'])}
            </Badge>
          </CardHeader>
          <CardContent className="grid gap-6">
            <p className="m-0 text-sm text-muted-foreground">
              {t(($) => $['inference.description'])}
            </p>
            <p className="m-0 text-sm">
              {t(($) => $['inference.month'], { month: current.month })}
            </p>
            <dl className="m-0 grid gap-4 sm:grid-cols-2">
              {(
                [
                  ['inference.monthlyCalls', current.monthlyCalls],
                  ['inference.remainingCalls', current.remainingCalls],
                  ['inference.monthlyCredits', current.monthlyTokenCredits],
                  ['inference.remainingCredits', current.remainingTokenCredits],
                  ['inference.usedCalls', current.usedCalls],
                  ['inference.reservedCredits', current.reservedTokenCredits],
                ] as const
              ).map(([label, value]) => (
                <div key={label} className="space-y-1">
                  <dt className="text-sm text-muted-foreground">{t(($) => $[label])}</dt>
                  <dd className="m-0 font-medium tabular-nums">{formatNumber(Number(value))}</dd>
                </div>
              ))}
            </dl>
            <p className="m-0 text-sm text-muted-foreground">
              {t(($) => $['inference.creditDescription'])}
            </p>
            <p className="m-0 text-sm">
              {t(($) => $[current.isEnabled ? 'inference.enabled' : 'inference.disabled'])}
            </p>
            {current.canManage ? (
              <InferenceSettings current={current} state={state} />
            ) : (
              <Button
                variant="outline"
                className="w-fit"
                disabled={state.query.isFetching}
                onClick={() => void state.query.refetch()}
              >
                <RefreshCwIcon aria-hidden="true" />
                {t(($) => $['inference.refresh'])}
              </Button>
            )}
          </CardContent>
        </Card>
      )}
    </QueryContent>
  );
}

function formValues(current: InferenceAllowance) {
  return { isEnabled: current.isEnabled, expectedVersion: current.version, reason: '' };
}

function InferenceSettings({
  current,
  state,
}: {
  current: InferenceAllowance;
  state: ReturnType<typeof useInferenceAllowance>;
}) {
  const { t } = useTranslation('organization');
  const id = useId();
  const { confirm } = useUnsavedChangesController();
  const { save, reload } = state;
  const busy = save.isPending || reload.isPending;
  const conflict = save.error instanceof ApiError && save.error.status === 409;
  const form = useForm({
    defaultValues: formValues(current),
    onSubmit: async ({ value }) => {
      try {
        const updated = await save.mutateAsync({ ...value, reason: value.reason.trim() });
        form.reset(formValues(updated));
      } catch {
        // Keep the selected setting and reason available beside the refusal.
      }
    },
  });
  const dirty = useSelector(form.store, (value) => !value.isDefaultValue);
  const changed = useSelector(form.store, (value) => value.values.isEnabled !== current.isEnabled);
  useUnsavedChanges(dirty || busy);
  useLayoutEffect(() => {
    if (!dirty && !busy && !save.error) form.reset(formValues(current));
  }, [current, dirty, busy, save.error, form]);
  return (
    <form
      className="grid gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (!busy && !conflict && changed) void form.handleSubmit();
      }}
    >
      <form.Field name="isEnabled">
        {(field) => (
          <label htmlFor={id} className="flex items-center gap-3 text-sm">
            <Checkbox
              id={id}
              checked={field.state.value}
              onCheckedChange={field.handleChange}
              onBlur={field.handleBlur}
              disabled={busy}
            />
            {t(($) => $['inference.enable'])}
          </label>
        )}
      </form.Field>
      <form.Field
        name="reason"
        validators={{
          onSubmit: ({ value }) =>
            value.trim() ? undefined : t(($) => $['inference.reasonRequired']),
        }}
      >
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['inference.reason'])}
            maxLength={500}
            rows={3}
            disabled={busy}
          />
        )}
      </form.Field>
      <div className="flex flex-wrap items-center gap-3">
        <Button type="submit" disabled={busy || !changed || conflict}>
          <SaveIcon aria-hidden="true" />
          {t(($) => $['inference.save'])}
        </Button>
        <Button
          type="button"
          variant="outline"
          disabled={busy}
          onClick={async () => {
            if (!(await confirm())) return;
            try {
              const updated = await reload.mutateAsync();
              form.reset(formValues(updated));
              save.reset();
            } catch {
              // Reload failures leave the unsaved setting and reason intact.
            }
          }}
        >
          <RefreshCwIcon aria-hidden="true" />
          {t(($) => $['inference.refresh'])}
        </Button>
        {save.isSuccess && !dirty && (
          <SaveStatus state="saved" label={t(($) => $['inference.saved'])} />
        )}
      </div>
      <ErrorMessage error={save.error ?? reload.error} />
    </form>
  );
}
