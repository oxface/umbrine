import { XIcon, ArrowRightIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogCancel,
  AlertDialogAction,
} from './alert-dialog';

export function UnsavedChangesDialog({
  open,
  onStay,
  onLeave,
}: {
  open: boolean;
  onStay?: () => void;
  onLeave?: () => void;
}) {
  const { t } = useTranslation('common');

  return (
    <AlertDialog
      open={open}
      onOpenChange={(nextOpen) => {
        if (!nextOpen) onStay?.();
      }}
    >
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{t(($) => $['unsavedChanges.title'])}</AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $['unsavedChanges.description'])}
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>
            <XIcon aria-hidden="true" />
            {t(($) => $['unsavedChanges.stay'])}
          </AlertDialogCancel>
          <AlertDialogAction variant="destructive" onClick={onLeave}>
            <ArrowRightIcon aria-hidden="true" />
            {t(($) => $['unsavedChanges.leave'])}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
