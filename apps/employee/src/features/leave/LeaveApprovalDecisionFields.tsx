import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import type { AbsenceDecision } from './api';

export function LeaveApprovalDecisionFields({
  disabled,
  onDecide,
}: {
  disabled: boolean;
  onDecide: (decision: AbsenceDecision, description?: string) => void;
}) {
  const { t } = useTranslation('leave');
  const [description, setDescription] = useState('');
  const [missingReason, setMissingReason] = useState(false);

  function submit(decision: AbsenceDecision) {
    const note = description.trim();
    if (decision === 'Declined' && !note) {
      setMissingReason(true);
      return;
    }
    onDecide(decision, note || undefined);
  }

  return (
    <fieldset className="min-w-0 space-y-3" disabled={disabled}>
      <legend className="mb-2 text-sm font-semibold">{t(($) => $.approvalDecision)}</legend>
      <TextField
        label={t(($) => $.decisionDescription)}
        description={t(($) => $.decisionDescriptionHelp)}
        value={description}
        onChange={(next) => {
          setDescription(next);
          setMissingReason(false);
        }}
        error={missingReason ? t(($) => $.rejectionDescriptionRequired) : undefined}
        rows={3}
        maxLength={1000}
        disabled={disabled}
      />
      <div className="flex flex-wrap gap-2">
        <Button type="button" disabled={disabled} onClick={() => submit('Accepted')}>
          {t(($) => $.approve)}
        </Button>
        <Button
          type="button"
          variant="outline"
          disabled={disabled}
          onClick={() => submit('Declined')}
        >
          {t(($) => $.decline)}
        </Button>
      </div>
    </fieldset>
  );
}
