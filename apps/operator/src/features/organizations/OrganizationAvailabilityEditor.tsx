import { useState } from 'react';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { TextField } from '@umbrine/ui/components/text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type {
  OrganizationAvailabilityState,
  useOrganizationAvailability,
} from './useOrganizationAvailability';

export function OrganizationAvailabilityEditor({
  current,
  change,
  onReload,
  onClose,
  onSaved,
}: {
  current: OrganizationAvailabilityState;
  change: ReturnType<typeof useOrganizationAvailability>['change'];
  onReload: () => Promise<boolean>;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { t } = useTranslation('operator');
  const [reason, setReason] = useState('');
  const obsolete = change.error instanceof ApiError && change.error.status === 409;
  useUnsavedChanges(reason.length > 0 || change.isPending);
  const action = t(($) => (current.isActive ? $.suspendOrganization : $.activateOrganization));

  return (
    <RecordPanel
      title={action}
      description={t(($) =>
        current.isActive ? $.suspendOrganizationHelp : $.activateOrganizationHelp,
      )}
      busy={change.isPending}
      onClose={onClose}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (change.isPending || obsolete || !reason.trim()) return;
          change.mutate(
            {
              isActive: !current.isActive,
              expectedVersion: current.version,
              reason: reason.trim(),
            },
            { onSuccess: onSaved },
          );
        }}
      >
        <TextField
          label={t(($) => $.reason)}
          value={reason}
          onChange={setReason}
          description={t(($) => $.availabilityReasonHint)}
          rows={3}
          maxLength={500}
          disabled={change.isPending}
        />
        <ErrorMessage error={change.error} />
        {obsolete ? (
          <Button
            type="button"
            variant="outline"
            className="justify-self-start"
            onClick={async () => {
              if (await onReload()) onClose();
            }}
          >
            {t(($) => $.reloadAvailability)}
          </Button>
        ) : (
          <Button
            type="submit"
            className="justify-self-start"
            variant={current.isActive ? 'destructive' : 'default'}
            disabled={!reason.trim() || change.isPending}
          >
            {change.isPending
              ? t(($) => $.saving)
              : t(($) =>
                  current.isActive
                    ? $.confirmOrganizationSuspension
                    : $.confirmOrganizationActivation,
                )}
          </Button>
        )}
      </form>
    </RecordPanel>
  );
}
