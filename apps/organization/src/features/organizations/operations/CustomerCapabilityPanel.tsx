import { useId, useState } from 'react';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useCustomerExpertPublishing } from './useCustomerOperations';

export function CustomerCapabilityPanel({
  organizationSlug,
  visible,
}: {
  organizationSlug: string;
  visible: boolean;
}) {
  const { t } = useTranslation('organization');
  const { query, save } = useCustomerExpertPublishing(organizationSlug, visible);
  return (
    <QueryContent state={query} loading={t(($) => $['capabilities.loading'])}>
      {(current) => (
        <CapabilitySettings
          key={current.organizationVersion}
          current={current}
          save={save}
          reload={async () => {
            await query.refetch();
            save.reset();
          }}
        />
      )}
    </QueryContent>
  );
}

type State = ReturnType<typeof useCustomerExpertPublishing>;

function CapabilitySettings({
  current,
  save,
  reload,
}: {
  current: NonNullable<State['query']['data']>;
  save: State['save'];
  reload: () => Promise<void>;
}) {
  const { t } = useTranslation('organization');
  const id = useId();
  const [enabled, setEnabled] = useState(current.organizationEnabled);
  const dirty = enabled !== current.organizationEnabled;
  const stale = save.error instanceof ApiError && save.error.status === 409;
  const gated = !current.policy.entitled || !current.policy.rolloutEligible;
  useUnsavedChanges(dirty || save.isPending);
  return (
    <Card>
      <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 text-base font-semibold">
          {t(($) => $['capabilities.expertPublishing'])}
        </h2>
        <Badge variant="outline">
          {t(
            ($) => $[gated ? 'capabilities.workforceRestricted' : 'capabilities.workforceAllowed'],
          )}
        </Badge>
      </CardHeader>
      <CardContent className="grid gap-4">
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['capabilities.description'])}
        </p>
        <label htmlFor={id} className="flex items-center gap-3 text-sm">
          <Checkbox
            id={id}
            checked={enabled}
            onCheckedChange={setEnabled}
            disabled={save.isPending}
          />
          {t(($) => $['capabilities.enable'])}
        </label>
        <div className="flex flex-wrap items-center gap-3">
          <Button
            variant="outline"
            disabled={!dirty || stale || save.isPending}
            onClick={() => save.mutate({ enabled, expectedVersion: current.organizationVersion })}
          >
            {t(($) => $['capabilities.save'])}
          </Button>
          {save.isSuccess && !dirty && (
            <SaveStatus state="saved" label={t(($) => $['capabilities.saved'])} />
          )}
          {stale && (
            <Button variant="ghost" onClick={() => void reload()}>
              {t(($) => $['capabilities.reload'])}
            </Button>
          )}
        </div>
        <ErrorMessage error={save.error} />
      </CardContent>
    </Card>
  );
}
