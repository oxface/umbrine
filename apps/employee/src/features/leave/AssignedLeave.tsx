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
import { LeaveApprovalDecisionFields } from './LeaveApprovalDecisionFields';
import { leaveApi, type AbsenceDecision, type AbsenceWorkspace, type AssignedAbsence } from './api';
import { useLeaveMutation } from './useLeaveWorkspace';

type DecisionAction = 'approval' | 'coverage';

type AssignedLeaveProps = {
  organizationSlug: string;
  assigned: AssignedAbsence;
  participants: AbsenceWorkspace['participants'];
  onSaved: () => void | Promise<void>;
} & (
  { onClose: () => void; action?: DecisionAction } | { onClose?: never; action: DecisionAction }
);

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
    ({
      action,
      decision,
      description,
    }: {
      action: DecisionAction;
      decision: AbsenceDecision;
      description?: string;
    }) => {
      const request = { decision, expectedVersion: absence.version };
      return action === 'approval'
        ? leaveApi.decideLeave(organizationSlug, absence.id, { ...request, description })
        : leaveApi.decideCoverage(organizationSlug, absence.id, request);
    },
  );
  useUnsavedChanges(save.isPending);

  const refreshInbox = () =>
    client.invalidateQueries({ queryKey: employeeInboxKey(user.id, organizationSlug) });
  const submitDecision = async (
    action: DecisionAction,
    decision: AbsenceDecision,
    description?: string,
  ) => {
    try {
      await save.mutateAsync({ action, decision, description });
    } catch (error) {
      if (error instanceof ApiError && [403, 404, 409, 422].includes(error.status)) {
        await refreshInbox();
      }
      return;
    }

    if (onClose) void refreshInbox();
    await onSaved();
  };

  const details = (
    <>
      <AbsenceSummary absence={absence} participants={participants} personName={personName} />
      {assigned.canApprove && selectedAction !== 'coverage' && (
        <LeaveApprovalDecisionFields
          key={absence.id}
          disabled={save.isPending}
          onDecide={(decision, description) =>
            void submitDecision('approval', decision, description)
          }
        />
      )}
      {assigned.canCover && selectedAction !== 'approval' && (
        <fieldset className="flex flex-wrap gap-2" disabled={save.isPending}>
          <legend className="mb-2 text-sm font-semibold">{t(($) => $.coverageResponse)}</legend>
          <Button
            type="button"
            disabled={save.isPending}
            onClick={() => void submitDecision('coverage', 'Accepted')}
          >
            {t(($) => $.acceptCoverage)}
          </Button>
          <Button
            type="button"
            variant="outline"
            disabled={save.isPending}
            onClick={() => void submitDecision('coverage', 'Declined')}
          >
            {t(($) => $.declineCoverage)}
          </Button>
        </fieldset>
      )}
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
