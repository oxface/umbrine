import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { AbsenceSummary } from './AbsenceSummary';
import { leaveApi, type AbsenceDetail, type AbsenceWorkspace } from './api';
import { useLeaveMutation } from './useLeaveWorkspace';

export type OwnLeaveAction = 'cancel' | 'replace' | 'correct';

export function OwnLeaveDetails({
  absence,
  participants,
  today,
  onAction,
  onClose,
}: {
  absence: AbsenceDetail;
  participants: AbsenceWorkspace['participants'];
  today: string;
  onAction: (action: OwnLeaveAction) => void;
  onClose: () => void;
}) {
  const { t } = useTranslation('leave');
  const canCancel =
    absence.kind === 'Leave' &&
    absence.period.startOn > today &&
    (absence.status === 'Pending' || absence.status === 'Confirmed');
  const canReplace = absence.status === 'Pending' && absence.coverageDecision === 'Declined';

  return (
    <RecordPanel title={t(($) => $.details)} onClose={onClose}>
      <AbsenceSummary absence={absence} participants={participants} />
      <div className="flex flex-wrap gap-2">
        {absence.kind === 'Sickness' && (
          <Button type="button" variant="outline" onClick={() => onAction('correct')}>
            {t(($) => $.correctSickness)}
          </Button>
        )}
        {canReplace && (
          <Button type="button" variant="outline" onClick={() => onAction('replace')}>
            {t(($) => $.changeCoverer)}
          </Button>
        )}
        {canCancel && (
          <Button type="button" variant="outline" onClick={() => onAction('cancel')}>
            {t(($) => $.cancelLeave)}
          </Button>
        )}
      </div>
    </RecordPanel>
  );
}

export function CancelLeave({
  organizationSlug,
  absence,
  participants,
  today,
  onClose,
  onSaved,
}: {
  organizationSlug: string;
  absence: AbsenceDetail;
  participants: AbsenceWorkspace['participants'];
  today: string;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { t } = useTranslation('leave');
  const save = useLeaveMutation(organizationSlug, () =>
    leaveApi.cancelLeave(organizationSlug, absence.id, { expectedVersion: absence.version }),
  );
  const canCancel =
    absence.period.startOn > today &&
    (absence.status === 'Pending' || absence.status === 'Confirmed');

  return (
    <RecordPanel
      title={t(($) => $.cancelLeave)}
      description={t(($) => $.cancellationDescription)}
      busy={save.isPending}
      onClose={onClose}
    >
      <AbsenceSummary absence={absence} participants={participants} />
      {!canCancel && <p className="text-sm">{t(($) => $.cannotCancel)}</p>}
      <ErrorMessage error={save.error} />
      <Button
        type="button"
        variant="destructive"
        disabled={save.isPending || !canCancel}
        onClick={() => save.mutate(undefined, { onSuccess: onSaved })}
      >
        {t(($) => $.confirmCancellation)}
      </Button>
    </RecordPanel>
  );
}
