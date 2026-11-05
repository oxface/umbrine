import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { ArchiveIcon, ArchiveRestoreIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogCancel,
  AlertDialogAction,
} from '@umbrine/ui/components/alert-dialog';
export function HiringArchiveButton({
  archived,
  disabled,
  pending,
  onConfirm,
}: {
  archived: boolean;
  disabled: boolean;
  pending: boolean;
  onConfirm: () => void;
}) {
  const [open, setOpen] = useState(false);
  const { t } = useTranslation('hiring');
  const { t: common } = useTranslation('common');
  const label = t(($) => $[archived ? 'record.restore' : 'record.archive']);
  const Icon = archived ? ArchiveRestoreIcon : ArchiveIcon;
  return (
    <>
      <Button variant="outline" disabled={disabled || pending} onClick={() => setOpen(true)}>
        <Icon aria-hidden="true" />
        {label}
      </Button>
      <AlertDialog open={open} onOpenChange={setOpen}>
        <AlertDialogContent>
          <AlertDialogTitle>{label}</AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $[archived ? 'record.restoreHelp' : 'record.archiveHelp'])}
          </AlertDialogDescription>
          <AlertDialogFooter>
            <AlertDialogCancel>{common(($) => $['actions.cancel'])}</AlertDialogCancel>
            <AlertDialogAction
              disabled={pending}
              onClick={() => {
                setOpen(false);
                onConfirm();
              }}
            >
              {label}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </>
  );
}
