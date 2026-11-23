import { useDiscardTimeEntry, type TimeEntry } from '@umbrine/time-reporting-work';
import { useTranslation } from '@umbrine/i18n';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from '@umbrine/ui/components/alert-dialog';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export function DiscardTimeEntry({
  organizationSlug,
  month,
  entry,
  disabled,
  onDiscarded,
}: {
  organizationSlug: string;
  month: string;
  entry: TimeEntry;
  disabled: boolean;
  onDiscarded: () => void;
}) {
  const { t } = useTranslation('timeReporting');
  const discard = useDiscardTimeEntry(organizationSlug, month);
  useUnsavedChanges(discard.isPending);

  return (
    <AlertDialog
      onOpenChange={(open, event) => {
        if (!open && discard.isPending) event.cancel();
        if (open) discard.reset();
      }}
    >
      <AlertDialogTrigger render={<Button type="button" variant="outline" disabled={disabled} />}>
        {t(($) => $.discard)}
      </AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{t(($) => $.discardTitle)}</AlertDialogTitle>
          <AlertDialogDescription>{t(($) => $.discardDescription)}</AlertDialogDescription>
        </AlertDialogHeader>
        <ErrorMessage error={discard.error} />
        <AlertDialogFooter>
          <AlertDialogCancel disabled={discard.isPending}>{t(($) => $.cancel)}</AlertDialogCancel>
          <AlertDialogAction
            type="button"
            variant="destructive"
            disabled={discard.isPending}
            onClick={() => discard.mutate(entry, { onSuccess: onDiscarded })}
          >
            {t(($) => $.discard)}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
