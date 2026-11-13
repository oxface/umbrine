import { XIcon, CheckIcon } from 'lucide-react';
import { useForm } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
} from '@umbrine/ui/components/alert-dialog';
import { useSelector } from '@tanstack/react-form';
import type { ScreeningOutcome, ScreeningReview } from './api';
import type { useScreeningDecision } from './useScreeningDecision';
export function ScreeningDecisionForm({
  outcome,
  basis,
  blocked,
  record,
  onClose,
}: {
  outcome: ScreeningOutcome;
  basis: ScreeningReview;
  blocked: boolean;
  record: ReturnType<typeof useScreeningDecision>['record'];
  onClose: () => void;
}) {
  const { t } = useTranslation('hiring');
  const { t: common } = useTranslation('common');
  const required = outcome === 'Reject' || !!basis.decision;
  const form = useForm({
    defaultValues: { reason: '' },
    onSubmit: async ({ value }) => {
      await record.mutateAsync({ outcome, reason: value.reason, basis });
      onClose();
    },
  });
  const dirty = useSelector(form.store, (s) => s.isDirty);
  useUnsavedChanges(dirty || record.isPending);
  return (
    <AlertDialog
      open
      onOpenChange={(open) => {
        if (!open && !record.isPending) onClose();
      }}
    >
      <AlertDialogContent>
        <AlertDialogTitle>{t(($) => $[`screening.${outcome}`])}</AlertDialogTitle>
        <AlertDialogDescription>{t(($) => $['screening.confirmHelp'])}</AlertDialogDescription>
        <form
          className="grid gap-4"
          onSubmit={(event) => {
            event.preventDefault();
            void form.handleSubmit().catch(() => {});
          }}
        >
          <form.Field
            name="reason"
            validators={{
              onChange: ({ value }) =>
                required && !value.trim() ? t(($) => $['screening.reasonRequired']) : undefined,
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $['screening.reason'])}
                description={t(
                  ($) => $[required ? 'screening.reasonRequired' : 'screening.reasonOptional'],
                )}
                rows={4}
                maxLength={8000}
                disabled={record.isPending}
              />
            )}
          </form.Field>
          <ErrorMessage error={record.error} />
          <AlertDialogFooter>
            <Button variant="outline" type="button" disabled={record.isPending} onClick={onClose}>
              <XIcon aria-hidden="true" />
              {common(($) => $['actions.cancel'])}
            </Button>
            <form.Subscribe selector={(s) => [s.canSubmit, s.values.reason] as const}>
              {([canSubmit, reason]) => (
                <Button
                  type="submit"
                  disabled={
                    !canSubmit || blocked || record.isPending || (required && !reason.trim())
                  }
                >
                  <CheckIcon aria-hidden="true" />
                  {t(($) => $[record.isPending ? 'screening.recording' : 'screening.confirm'])}
                </Button>
              )}
            </form.Subscribe>
          </AlertDialogFooter>
        </form>
      </AlertDialogContent>
    </AlertDialog>
  );
}
