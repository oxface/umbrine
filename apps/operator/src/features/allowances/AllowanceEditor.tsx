import { PencilIcon, SaveIcon, BanIcon, RefreshCwIcon, XIcon } from 'lucide-react';
import { useState } from 'react';
import { ApiError } from '@umbrine/api-client';
import { formatNumber, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { TextField } from '@umbrine/ui/components/text-field';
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

export function AllowanceEditor({
  data,
  state,
}: {
  data: AllowanceOverview;
  state: ReturnType<typeof useAllowance>;
}) {
  const { t } = useTranslation('operator');
  const [editing, setEditing] = useState(false);
  const [revoking, setRevoking] = useState(false);
  const [calls, setCalls] = useState(String(data.policy.monthlyCalls));
  const [tokens, setTokens] = useState(String(data.policy.monthlyTokens));
  const [reason, setReason] = useState('');
  const [invalid, setInvalid] = useState(false);
  const dirty =
    calls !== String(data.policy.monthlyCalls) ||
    tokens !== String(data.policy.monthlyTokens) ||
    reason.length > 0;
  useUnsavedChanges(dirty || state.change.isPending);
  const { confirm } = useUnsavedChangesController();
  const validate = () => {
    const valid =
      /^\d+$/.test(calls) &&
      /^\d+$/.test(tokens) &&
      Number(calls) <= 1_000_000_000 &&
      Number(tokens) <= 1_000_000_000_000 &&
      reason.trim().length > 0;
    setInvalid(!valid);
    return valid;
  };
  const save = (revoke: boolean) => {
    if (!validate()) return;
    state.change.mutate({
      monthlyCalls: revoke ? 0 : Number(calls),
      monthlyTokens: revoke ? 0 : Number(tokens),
      expectedVersion: data.policy.version,
      reason: reason.trim(),
    });
  };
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
    setCalls(String(data.policy.monthlyCalls));
    setTokens(String(data.policy.monthlyTokens));
    setReason('');
    setInvalid(false);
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
          {state.change.isSuccess && <p role="status">{t(($) => $.saved)}</p>}
        </CardContent>
      </Card>
      {editing && state.canManage && (
        <RecordPanel
          title={t(($) => $.editLimits)}
          description={t(($) => $.editDescription)}
          busy={state.change.isPending}
          onClose={close}
          footer={
            <div className="flex flex-wrap gap-3">
              <Button disabled={state.change.isPending} onClick={() => save(false)}>
                <SaveIcon aria-hidden="true" />
                {t(($) => (state.change.isPending ? $.saving : $.save))}
              </Button>
              <Button
                variant="destructive"
                disabled={
                  state.change.isPending ||
                  (Number(data.policy.monthlyCalls) === 0 &&
                    Number(data.policy.monthlyTokens) === 0)
                }
                onClick={() => {
                  if (validate()) setRevoking(true);
                }}
              >
                <BanIcon aria-hidden="true" />
                {t(($) => $.revoke)}
              </Button>
            </div>
          }
        >
          {usage}
          <div className="grid gap-4 sm:grid-cols-2">
            <TextField
              label={t(($) => $.calls)}
              value={calls}
              onChange={(value) => {
                state.change.reset();
                setCalls(value);
              }}
              disabled={state.change.isPending}
            />
            <TextField
              label={t(($) => $.tokens)}
              value={tokens}
              onChange={(value) => {
                state.change.reset();
                setTokens(value);
              }}
              disabled={state.change.isPending}
            />
          </div>
          <TextField
            label={t(($) => $.reason)}
            value={reason}
            onChange={(value) => {
              state.change.reset();
              setReason(value);
            }}
            rows={3}
            maxLength={1000}
            description={t(($) => $.reasonHint)}
            disabled={state.change.isPending}
          />
          {invalid && (
            <p role="alert" className="text-sm text-destructive">
              {t(($) => $.invalid)}
            </p>
          )}
          <ErrorMessage error={state.change.error} />
          {state.change.error instanceof ApiError && state.change.error.status === 409 && (
            <Button
              variant="outline"
              onClick={async () => {
                if (await confirm()) {
                  await state.query.refetch();
                  state.change.reset();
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
              if (!state.change.isPending) setRevoking(open);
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
                <AlertDialogCancel disabled={state.change.isPending}>
                  <XIcon aria-hidden="true" />
                  {t(($) => $.cancel)}
                </AlertDialogCancel>
                <AlertDialogAction
                  variant="destructive"
                  disabled={state.change.isPending}
                  onClick={() => save(true)}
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
