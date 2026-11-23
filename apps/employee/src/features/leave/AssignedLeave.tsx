import { useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { employeeInboxKey } from '../inbox/api';
import { AbsenceSummary } from './AbsenceSummary';
import { leaveApi, type AbsenceDecision, type AbsenceWorkspace, type AssignedAbsence } from './api';
import { useLeaveMutation } from './useLeaveWorkspace';

type DecisionAction = 'approval' | 'coverage';

type AssignedLeaveProps = {
  organizationSlug: string;
  assigned: AssignedAbsence;
  participants: AbsenceWorkspace['participants'];
  onSaved: () => void | Promise<void>;
} & ({ onClose: () => void; action?: never } | { onClose?: never; action: DecisionAction });

export function AssignedLeave({
  organizationSlug,
  assigned,
  participants,
  action: selectedAction,
  onClose,
  onSaved,
}: AssignedLeaveProps) {
  const { t } = useTranslation('leave');
  const { user } = useAccount();
  const client = useQueryClient();
  const { absence, personName } = assigned;
  const save = useLeaveMutation(
    organizationSlug,
    ({ action, decision }: { action: DecisionAction; decision: AbsenceDecision }) => {
      const request = { decision, expectedVersion: absence.version };
      return action === 'approval'
        ? leaveApi.decideLeave(organizationSlug, absence.id, request)
        : leaveApi.decideCoverage(organizationSlug, absence.id, request);
    },
  );
  useUnsavedChanges(save.isPending);

  const refreshInbox = () =>
    client.invalidateQueries({ queryKey: employeeInboxKey(user.id, organizationSlug) });
  const submitDecision = async (action: DecisionAction, decision: AbsenceDecision) => {
    try {
      await save.mutateAsync({ action, decision });
    } catch (error) {
      if (error instanceof ApiError && [403, 404, 409, 422].includes(error.status)) {
        await refreshInbox();
      }
      return;
    }

    if (onClose) void refreshInbox();
    await onSaved();
  };

  const actions = [
    {
      name: 'approval',
      enabled: assigned.canApprove,
      heading: 'approvalDecision',
      accept: 'approve',
      decline: 'decline',
    },
    {
      name: 'coverage',
      enabled: assigned.canCover,
      heading: 'coverageResponse',
      accept: 'acceptCoverage',
      decline: 'declineCoverage',
    },
  ] as const;
  const details = (
    <>
      <AbsenceSummary absence={absence} participants={participants} personName={personName} />
      {actions
        .filter(
          ({ name, enabled }) =>
            enabled && (selectedAction === undefined || selectedAction === name),
        )
        .map(({ name, heading, accept, decline }) => (
          <fieldset className="flex flex-wrap gap-2" key={name}>
            <legend className="mb-2 text-sm font-semibold">{t(($) => $[heading])}</legend>
            <Button
              type="button"
              disabled={save.isPending}
              onClick={() => void submitDecision(name, 'Accepted')}
            >
              {t(($) => $[accept])}
            </Button>
            <Button
              type="button"
              variant="outline"
              disabled={save.isPending}
              onClick={() => void submitDecision(name, 'Declined')}
            >
              {t(($) => $[decline])}
            </Button>
          </fieldset>
        ))}
      <ErrorMessage error={save.error} />
    </>
  );

  return onClose ? (
    <RecordPanel title={t(($) => $.details)} busy={save.isPending} onClose={onClose}>
      {details}
    </RecordPanel>
  ) : (
    <div className="space-y-4">{details}</div>
  );
}
