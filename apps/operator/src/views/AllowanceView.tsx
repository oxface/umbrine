import { ApiError } from '@umbrine/api-client';
import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useTranslation, formatNumber } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { TextField } from '@umbrine/ui/components/text-field';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import { useAllowance, type AllowanceOverview } from '../hooks/useAllowance';
export function AllowanceView({ slug }: { slug?: string }) {
  const { t } = useTranslation('operator');
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 10 });
  const state = useAllowance(slug, page);
  return (
    <div className="space-y-6">
      <Link to="/">← {t(($) => $.back)}</Link>
      <h1>{slug ? (state.organization.data?.name ?? slug) : t(($) => $.installation)}</h1>
      <p className="text-sm text-muted-foreground">
        {t(($) => (slug ? $.organizationDescription : $.installationDescription))}
      </p>
      <QueryContent state={state.query} loading={t(($) => $.loading)}>
        {(data) => <AllowanceEditor key={data.policy.version} data={data} state={state} />}
      </QueryContent>
      <AuditHistory
        title={t(($) => $.history)}
        entries={state.history.data?.items}
        pending={state.history.isPending}
        error={state.history.error}
        actorName={(id) =>
          state.history.data?.items.find((entry) => entry.actorId === id)?.details?.actorName
        }
        renderEvent={(entry) => ({
          title: t(($) => (entry.details ? $.changed : $.unknown)),
          details: entry.details && (
            <div className="space-y-2">
              <p className="m-0">{entry.details.reason}</p>
              <p className="m-0">
                {t(($) => $.change, {
                  beforeCalls: formatNumber(Number(entry.details.before.monthlyCalls)),
                  beforeTokens: formatNumber(Number(entry.details.before.monthlyTokens)),
                  afterCalls: formatNumber(Number(entry.details.after.monthlyCalls)),
                  afterTokens: formatNumber(Number(entry.details.after.monthlyTokens)),
                })}
              </p>
            </div>
          ),
        })}
      />
      <CollectionPagination
        total={Number(state.history.data?.totalCount ?? 0)}
        pageIndex={page.pageIndex}
        pageSize={page.pageSize}
        onPageChange={(pageIndex) => setPage({ ...page, pageIndex })}
        onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
      />
    </div>
  );
}
function AllowanceEditor({
  data,
  state,
}: {
  data: AllowanceOverview;
  state: ReturnType<typeof useAllowance>;
}) {
  const { t } = useTranslation('operator');
  const [calls, setCalls] = useState(String(data.policy.monthlyCalls));
  const [tokens, setTokens] = useState(String(data.policy.monthlyTokens));
  const [reason, setReason] = useState('');
  const [invalid, setInvalid] = useState(false);
  const dirty =
    calls !== String(data.policy.monthlyCalls) ||
    tokens !== String(data.policy.monthlyTokens) ||
    reason.length > 0;
  useUnsavedChanges(dirty);
  const { confirm } = useUnsavedChangesController();
  const save = (revoke: boolean) => {
    const valid =
      /^\d+$/.test(calls) &&
      /^\d+$/.test(tokens) &&
      Number(calls) <= 1_000_000_000 &&
      Number(tokens) <= 1_000_000_000_000 &&
      reason.trim().length > 0;
    setInvalid(!valid);
    if (!valid) return;
    state.change.mutate({
      monthlyCalls: revoke ? 0 : Number(calls),
      monthlyTokens: revoke ? 0 : Number(tokens),
      expectedVersion: data.policy.version,
      reason: reason.trim(),
    });
  };
  return (
    <Card>
      <CardHeader>
        <h2 className="m-0 text-lg font-semibold">{t(($) => $.allowance)}</h2>
        <p>{t(($) => $.month, { month: data.usage.month })}</p>
        <p className="m-0">
          {t(($) => $.usage, {
            calls: formatNumber(Number(data.usage.calls)),
            tokens: formatNumber(Number(data.usage.reservedTokens)),
          })}
        </p>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.usageDescription)}</p>
      </CardHeader>
      <CardContent className="grid gap-6">
        <p className="m-0 text-sm">{t(($) => $.editDescription)}</p>
        <div className="grid gap-5 sm:grid-cols-2">
          <TextField
            label={t(($) => $.calls)}
            value={calls}
            onChange={(value) => {
              state.change.reset();
              setCalls(value);
            }}
            disabled={!state.canManage || state.change.isPending}
          />
          <TextField
            label={t(($) => $.tokens)}
            value={tokens}
            onChange={(value) => {
              state.change.reset();
              setTokens(value);
            }}
            disabled={!state.canManage || state.change.isPending}
          />
        </div>
        {state.canManage ? (
          <>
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
              <p role="alert" className="text-destructive">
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
                {t(($) => $.reload)}
              </Button>
            )}
            <div className="flex flex-wrap gap-3">
              <Button onClick={() => save(false)} disabled={state.change.isPending}>
                {t(($) => (state.change.isPending ? $.saving : $.save))}
              </Button>
              <Button
                variant="outline"
                onClick={() => save(true)}
                disabled={
                  state.change.isPending ||
                  (data.policy.monthlyCalls === 0 && data.policy.monthlyTokens === 0)
                }
              >
                {t(($) => $.revoke)}
              </Button>
            </div>
            {state.change.isSuccess && <p role="status">{t(($) => $.saved)}</p>}
          </>
        ) : (
          <p>{t(($) => $.readOnly)}</p>
        )}
      </CardContent>
    </Card>
  );
}
