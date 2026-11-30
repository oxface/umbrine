import { useMutation } from '@tanstack/react-query';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import {
  employmentApi,
  type EmploymentCorrectionReview,
  type PersonEmploymentWorkspace,
} from './api';

export function EmploymentCorrectionReviewPanel({
  path,
  correction,
  onClose,
  onSaved,
}: {
  path: Parameters<typeof employmentApi.confirmCorrection>[0];
  correction: EmploymentCorrectionReview;
  onClose: () => void;
  onSaved: (workspace: PersonEmploymentWorkspace) => Promise<void>;
}) {
  const { t } = useTranslation('personnel');
  const locale = useLocale();
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const describe = ({ startOn, source }: EmploymentCorrectionReview['before']) => {
    const start = dates.format(new Date(`${startOn}T00:00:00Z`));
    return source
      ? t(($) => $['employment.correction.facts'], {
          start,
          source: t(($) => $[`employment.source.${source}`]),
        })
      : start;
  };
  const decision = useMutation({
    mutationFn: (action: 'confirm' | 'withdraw') =>
      action === 'confirm'
        ? employmentApi.confirmCorrection(path, correction.periodId, correction.correctionId)
        : employmentApi.withdrawCorrection(path, correction.periodId, correction.correctionId),
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });

  return (
    <RecordPanel
      title={t(($) => $['employment.correction.review'])}
      description={t(($) => $['employment.correction.reviewHelp'])}
      busy={decision.isPending}
      onClose={onClose}
    >
      <dl className="m-0 grid gap-4">
        {[
          [t(($) => $['employment.correction.before']), describe(correction.before)],
          [t(($) => $['employment.correction.proposed']), describe(correction.proposed)],
          [t(($) => $['employment.correction.evidence']), correction.evidenceReference],
          [t(($) => $['employment.correction.reason']), correction.reason],
          [
            t(($) => $['employment.correction.proposedBy']),
            correction.proposedByName ?? correction.proposedBy,
          ],
        ].map(([label, value]) => (
          <div key={label}>
            <dt className="text-sm text-muted-foreground">{label}</dt>
            <dd className="m-0 whitespace-pre-wrap break-words text-sm font-medium">{value}</dd>
          </div>
        ))}
      </dl>
      <ErrorMessage error={decision.error} />
      <div className="flex flex-wrap gap-2">
        {correction.canConfirm && (
          <Button disabled={decision.isPending} onClick={() => decision.mutate('confirm')}>
            {t(($) => $['employment.correction.confirm'])}
          </Button>
        )}
        {correction.canWithdraw && (
          <Button
            variant="outline"
            disabled={decision.isPending}
            onClick={() => decision.mutate('withdraw')}
          >
            {t(($) => $['employment.correction.withdraw'])}
          </Button>
        )}
      </div>
    </RecordPanel>
  );
}
