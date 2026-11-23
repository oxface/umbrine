import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { leaveApi, type AbsenceDetail } from './api';
import { personOptions } from './LeavePeopleFields';
import { useLeaveMutation, useLeaveOptions } from './useLeaveWorkspace';

export function ReplaceLeaveCoverer({
  organizationSlug,
  absence,
  onClose,
  onSaved,
}: {
  organizationSlug: string;
  absence: AbsenceDetail;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { t } = useTranslation('leave');
  const [replacement, setReplacement] = useState('');
  const [expectedVersion] = useState(absence.version);
  const options = useLeaveOptions(organizationSlug);
  const save = useLeaveMutation(organizationSlug, (coveringUserId: string) =>
    leaveApi.changeCoverer(organizationSlug, absence.id, { coveringUserId, expectedVersion }),
  );
  const stale = expectedVersion !== absence.version;
  const coverers = (options.data?.coverers ?? []).filter(
    ({ userId }) => userId !== absence.coveringUserId,
  );
  const eligible = coverers.some(({ userId }) => userId === replacement);
  useUnsavedChanges(Boolean(replacement) || save.isPending);

  return (
    <RecordPanel title={t(($) => $.changeCoverer)} busy={save.isPending} onClose={onClose}>
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (eligible && !stale && !save.isPending) {
            save.mutate(replacement, {
              onSuccess: () => {
                setReplacement('');
                onSaved();
              },
            });
          }
        }}
      >
        <QueryContent state={options} loading={t(($) => $.loadingChoices)}>
          {() =>
            coverers.length ? (
              <FieldSelect
                label={t(($) => $.coverer)}
                value={replacement}
                options={personOptions(coverers)}
                onChange={setReplacement}
                disabled={stale || save.isPending}
              />
            ) : (
              <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noCoverers)}</p>
            )
          }
        </QueryContent>
        {stale && (
          <p role="alert" className="m-0 text-sm text-destructive">
            {t(($) => $.stale)}
          </p>
        )}
        <ErrorMessage error={save.error} />
        <Button
          type="submit"
          className="justify-self-start"
          disabled={stale || save.isPending || !eligible}
        >
          {t(($) => $.changeCoverer)}
        </Button>
      </form>
    </RecordPanel>
  );
}
