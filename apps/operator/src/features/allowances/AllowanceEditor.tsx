import { PencilIcon, SaveIcon, BanIcon, RefreshCwIcon, XIcon } from 'lucide-react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useId, useLayoutEffect, useState } from 'react';
import { ApiError } from '@umbrine/api-client';
import { formatNumber, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { Progress } from '@umbrine/ui/components/progress';
import { Badge } from '@umbrine/ui/components/badge';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogAction,
  AlertDialogCancel,
} from '@umbrine/ui/components/alert-dialog';
import type { useAllowance, AllowanceOverview } from './useAllowance';

function formValues(data: AllowanceOverview) {
  return {
    calls: String(data.policy.monthlyCalls),
    tokens: String(data.policy.monthlyTokens),
    reason: '',
    expectedVersion: data.policy.version,
  };
}

export function AllowanceEditor({
  data,
  state,
}: {
  data: AllowanceOverview;
  state: ReturnType<typeof useAllowance>;
}) {
  const { t } = useTranslation('operator');
  const formId = useId();
  const [editing, setEditing] = useState(false);
  const [revoking, setRevoking] = useState(false);
  const [reloading, setReloading] = useState(false);
  const [reloadError, setReloadError] = useState<Error | null>(null);
  const conflict = state.change.error instanceof ApiError && state.change.error.status === 409;
  const form = useForm({
    defaultValues: formValues(data),
    onSubmitMeta: { action: 'save' as 'save' | 'confirmRevoke' | 'revoke' },
    onSubmit: async ({ value, meta }) => {
      if (!state.canManage || state.change.isPending || reloading || conflict) return;
      if (meta.action === 'confirmRevoke') {
        setRevoking(true);
        return;
      }

      try {
        const updated = await state.change.mutateAsync({
          monthlyCalls: meta.action === 'revoke' ? 0 : Number(value.calls),
          monthlyTokens: meta.action === 'revoke' ? 0 : Number(value.tokens),
          expectedVersion: value.expectedVersion,
          reason: value.reason.trim(),
        });
        form.reset(formValues(updated));
        setEditing(false);
        setRevoking(false);
      } catch {
        // Keep the submitted limits, reason and version beside the refusal.
      }
    },
  });
  const dirty = useSelector(form.store, (value) => !value.isDefaultValue);
  const submitting = useSelector(form.store, (value) => value.isSubmitting);
  const reason = useSelector(form.store, (value) => value.values.reason);
  const busy = state.change.isPending || reloading || submitting;
  useUnsavedChanges(dirty || busy);
  const { confirm } = useUnsavedChangesController();
  useLayoutEffect(() => {
    if (!dirty && !busy && !state.change.error) form.reset(formValues(data));
  }, [data, dirty, busy, state.change.error, form]);
  const usage = (
    <div className="space-y-4">
      <p className="m-0 text-xs text-muted-foreground">
        {t(($) => $.month, { month: data.usage.month })}
      </p>
      <UsageMetric
        label={t(($) => $.calls)}
        used={Number(data.usage.calls)}
        limit={Number(data.policy.monthlyCalls)}
      />
      <UsageMetric
        label={t(($) => $.tokens)}
        used={Number(data.usage.reservedTokens)}
        limit={Number(data.policy.monthlyTokens)}
      />
    </div>
  );
  const close = () => {
    setEditing(false);
    setRevoking(false);
    form.reset(formValues(data));
    setReloadError(null);
    state.change.reset();
  };
  return (
    <>
      <Card>
        <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
          <h2 className="m-0 text-lg font-semibold">{t(($) => $.allowance)}</h2>
          {state.canManage && (
            <Button variant="outline" onClick={() => setEditing(true)}>
              <PencilIcon aria-hidden="true" />
              {t(($) => $.editLimits)}
            </Button>
          )}
        </CardHeader>
        <CardContent className="space-y-4">
          {usage}
          <p className="m-0 text-sm text-muted-foreground">{t(($) => $.usageDescription)}</p>
          {!state.canManage && <p>{t(($) => $.readOnly)}</p>}
          {state.change.isSuccess && !dirty && <p role="status">{t(($) => $.saved)}</p>}
        </CardContent>
      </Card>
      {editing && state.canManage && (
        <RecordPanel
          title={t(($) => $.editLimits)}
          description={t(($) => $.editDescription)}
          busy={busy}
          onClose={close}
          footer={
            <div className="flex flex-wrap gap-3">
              <Button type="submit" form={formId} disabled={busy || conflict}>
                <SaveIcon aria-hidden="true" />
                {t(($) => (state.change.isPending ? $.saving : $.save))}
              </Button>
              <Button
                variant="destructive"
                disabled={
                  busy ||
                  conflict ||
                  (Number(data.policy.monthlyCalls) === 0 &&
                    Number(data.policy.monthlyTokens) === 0)
                }
                onClick={() => void form.handleSubmit({ action: 'confirmRevoke' })}
              >
                <BanIcon aria-hidden="true" />
                {t(($) => $.revoke)}
              </Button>
            </div>
          }
        >
          {usage}
          <form
            id={formId}
            className="grid gap-4"
            onSubmit={(event) => {
              event.preventDefault();
              if (!busy && !conflict) void form.handleSubmit();
            }}
          >
            <div className="grid gap-4 sm:grid-cols-2">
              <form.Field
                name="calls"
                validators={{
                  onSubmit: ({ value }) =>
                    /^\d+$/.test(value) && Number(value) <= 1_000_000_000
                      ? undefined
                      : t(($) => $.invalid),
                }}
              >
                {(field) => (
                  <FormTextField field={field} label={t(($) => $.calls)} disabled={busy} />
                )}
              </form.Field>
              <form.Field
                name="tokens"
                validators={{
                  onSubmit: ({ value }) =>
                    /^\d+$/.test(value) && Number(value) <= 1_000_000_000_000
                      ? undefined
                      : t(($) => $.invalid),
                }}
              >
                {(field) => (
                  <FormTextField field={field} label={t(($) => $.tokens)} disabled={busy} />
                )}
              </form.Field>
            </div>
            <form.Field
              name="reason"
              validators={{
                onSubmit: ({ value }) => (value.trim() ? undefined : t(($) => $.invalid)),
              }}
            >
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.reason)}
                  rows={3}
                  maxLength={1000}
                  description={t(($) => $.reasonHint)}
                  disabled={busy}
                />
              )}
            </form.Field>
          </form>
          <ErrorMessage error={reloadError ?? state.change.error} />
          {conflict && (
            <Button
              variant="outline"
              disabled={busy}
              onClick={async () => {
                if (busy || !(await confirm())) return;
                setReloading(true);
                setReloadError(null);
                try {
                  const result = await state.query.refetch();
                  if (result.isSuccess) {
                    form.reset(formValues(result.data));
                    state.change.reset();
                  } else {
                    setReloadError(result.error);
                  }
                } finally {
                  setReloading(false);
                }
              }}
            >
              <RefreshCwIcon aria-hidden="true" />
              {t(($) => $.reload)}
            </Button>
          )}
          <AlertDialog
            open={revoking}
            onOpenChange={(open) => {
              if (!busy) setRevoking(open);
            }}
          >
            <AlertDialogContent>
              <AlertDialogHeader>
                <AlertDialogTitle>{t(($) => $.revokeTitle)}</AlertDialogTitle>
                <AlertDialogDescription>{t(($) => $.revokeHelp)}</AlertDialogDescription>
              </AlertDialogHeader>
              <p className="whitespace-pre-wrap text-sm">{reason}</p>
              <ErrorMessage error={state.change.error} />
              <AlertDialogFooter>
                <AlertDialogCancel disabled={busy}>
                  <XIcon aria-hidden="true" />
                  {t(($) => $.cancel)}
                </AlertDialogCancel>
                <AlertDialogAction
                  variant="destructive"
                  disabled={busy || conflict}
                  onClick={(event) => {
                    event.preventDefault();
                    void form.handleSubmit({ action: 'revoke' });
                  }}
                >
                  <BanIcon aria-hidden="true" />
                  {t(($) => $.revoke)}
                </AlertDialogAction>
              </AlertDialogFooter>
            </AlertDialogContent>
          </AlertDialog>
        </RecordPanel>
      )}
    </>
  );
}

function UsageMetric({ label, used, limit }: { label: string; used: number; limit: number }) {
  const { t } = useTranslation('operator');
  const description = t(($) => $.usageLimit, {
    used: formatNumber(used),
    limit: formatNumber(limit),
  });
  return (
    <div className="space-y-2">
      <div className="flex flex-wrap items-center justify-between gap-2 text-sm">
        <span>{label}</span>
        <strong className="tabular-nums">{description}</strong>
      </div>
      {limit > 0 ? (
        <Progress
          value={Math.min(used, limit)}
          max={limit}
          aria-label={t(($) => $.usageMetric, { limit: label })}
          aria-valuetext={description}
        />
      ) : (
        <Badge variant="outline">{t(($) => $.unavailable)}</Badge>
      )}
    </div>
  );
}
