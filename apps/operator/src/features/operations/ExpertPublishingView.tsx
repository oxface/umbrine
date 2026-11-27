import { useId, useState } from 'react';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useExpertPublishing, type ExpertPublishingAvailability } from './useOperatorOperations';

export function ExpertPublishingView({ slug, visible }: { slug: string; visible: boolean }) {
  const { t } = useTranslation('operator');
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 10 });
  const [editing, setEditing] = useState<ExpertPublishingAvailability>();
  const [saved, setSaved] = useState(false);
  const { policy, history, change, canManage } = useExpertPublishing(slug, visible, page);
  const entries = history.data?.items;
  return (
    <div className="grid gap-5">
      <QueryContent state={policy} loading={t(($) => $.loading)}>
        {(current) => (
          <Card>
            <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
              <h2 className="m-0 text-base font-semibold">{t(($) => $.expertPublishing)}</h2>
              {canManage && (
                <Button
                  variant="outline"
                  onClick={() => {
                    change.reset();
                    setEditing(current);
                    setSaved(false);
                  }}
                >
                  {t(($) => $.editControls)}
                </Button>
              )}
            </CardHeader>
            <CardContent className="grid gap-4">
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $.expertPublishingDescription)}
              </p>
              <dl className="m-0 grid gap-3 sm:grid-cols-3">
                <Control label={t(($) => $.entitlement)} enabled={current.policy.entitled} />
                <Control label={t(($) => $.rollout)} enabled={current.policy.rolloutEligible} />
                <Control
                  label={t(($) => $.customerSetting)}
                  enabled={current.organizationEnabled}
                />
              </dl>
              {saved && <SaveStatus state="saved" label={t(($) => $.controlsSaved)} />}
            </CardContent>
          </Card>
        )}
      </QueryContent>
      <div>
        <AuditHistory
          title={t(($) => $.controlsHistory)}
          entries={entries}
          pending={history.isPending}
          error={history.error}
          actorName={(id) => entries?.find((entry) => entry.actorId === id)?.details.actorName}
          renderEvent={(entry) => ({
            title: t(($) => $.controlsChanged),
            details: (
              <div className="grid gap-1">
                <p className="m-0 wrap-break-word">{entry.details.reason}</p>
                <p className="m-0 text-muted-foreground">
                  {t(($) => $.controlsHistorySummary, {
                    entitlementBefore: t(
                      ($) => $[entry.details.before.entitled ? 'allowed' : 'restricted'],
                    ),
                    entitlementAfter: t(
                      ($) => $[entry.details.after.entitled ? 'allowed' : 'restricted'],
                    ),
                    rolloutBefore: t(
                      ($) => $[entry.details.before.rolloutEligible ? 'allowed' : 'restricted'],
                    ),
                    rolloutAfter: t(
                      ($) => $[entry.details.after.rolloutEligible ? 'allowed' : 'restricted'],
                    ),
                  })}
                </p>
              </div>
            ),
          })}
        />
        {Number(history.data?.totalCount ?? 0) > page.pageSize && (
          <CollectionPagination
            total={Number(history.data?.totalCount)}
            {...page}
            onPageChange={(pageIndex) => setPage({ ...page, pageIndex })}
            onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
          />
        )}
      </div>
      {editing && canManage && (
        <ControlsEditor
          key={editing.policy.version}
          current={editing}
          change={change}
          onClose={() => setEditing(undefined)}
          onSaved={() => {
            setSaved(true);
            setEditing(undefined);
            setPage((value) => ({ ...value, pageIndex: 0 }));
          }}
          onReload={async () => {
            const result = await policy.refetch();
            if (result.isSuccess) {
              setEditing(result.data);
              change.reset();
            }
          }}
        />
      )}
    </div>
  );
}

function Control({ label, enabled }: { label: string; enabled: boolean }) {
  const { t } = useTranslation('operator');
  return (
    <div className="rounded-lg border border-border p-3">
      <dt className="text-sm">{label}</dt>
      <dd className="m-0 mt-2">
        <Badge variant={enabled ? 'secondary' : 'outline'}>
          {t(($) => $[enabled ? 'allowed' : 'restricted'])}
        </Badge>
      </dd>
    </div>
  );
}

function ControlsEditor({
  current,
  change,
  onClose,
  onSaved,
  onReload,
}: {
  current: ExpertPublishingAvailability;
  change: ReturnType<typeof useExpertPublishing>['change'];
  onClose: () => void;
  onSaved: () => void;
  onReload: () => Promise<void>;
}) {
  const { t } = useTranslation('operator');
  const entitlementId = useId();
  const rolloutId = useId();
  const [entitled, setEntitled] = useState(current.policy.entitled);
  const [rolloutEligible, setRollout] = useState(current.policy.rolloutEligible);
  const [reason, setReason] = useState('');
  const changed =
    entitled !== current.policy.entitled || rolloutEligible !== current.policy.rolloutEligible;
  const conflict = change.error instanceof ApiError && change.error.status === 409;
  useUnsavedChanges(changed || Boolean(reason.trim()) || change.isPending);
  return (
    <RecordPanel
      title={t(($) => $.editControls)}
      onClose={onClose}
      busy={change.isPending}
      footer={
        <Button
          disabled={!changed || !reason.trim() || change.isPending || conflict}
          onClick={() =>
            change.mutate(
              {
                entitled,
                rolloutEligible,
                reason: reason.trim(),
                expectedVersion: current.policy.version,
              },
              { onSuccess: onSaved },
            )
          }
        >
          {t(($) => $.saveControls)}
        </Button>
      }
    >
      <label htmlFor={entitlementId} className="flex items-center gap-3 text-sm">
        <Checkbox
          id={entitlementId}
          checked={entitled}
          onCheckedChange={setEntitled}
          disabled={change.isPending}
        />
        {t(($) => $.grantEntitlement)}
      </label>
      <label htmlFor={rolloutId} className="flex items-center gap-3 text-sm">
        <Checkbox
          id={rolloutId}
          checked={rolloutEligible}
          onCheckedChange={setRollout}
          disabled={change.isPending}
        />
        {t(($) => $.includeRollout)}
      </label>
      <TextField
        label={t(($) => $.reason)}
        value={reason}
        onChange={setReason}
        rows={3}
        maxLength={500}
        disabled={change.isPending}
      />
      <ErrorMessage error={change.error} />
      {conflict && (
        <Button variant="outline" onClick={() => void onReload()}>
          {t(($) => $.reloadControls)}
        </Button>
      )}
    </RecordPanel>
  );
}
