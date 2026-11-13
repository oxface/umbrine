import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { ArchiveIcon, ArchiveRestoreIcon, XIcon } from 'lucide-react';
import { ActionsMenu } from '@umbrine/ui/components/actions-menu';
import { DropdownMenuItem } from '@umbrine/ui/components/dropdown-menu';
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
      <ActionsMenu disabled={disabled || pending}>
        <DropdownMenuItem onClick={() => setOpen(true)}>
          <Icon aria-hidden="true" />
          {label}
        </DropdownMenuItem>
      </ActionsMenu>
      <AlertDialog open={open} onOpenChange={setOpen}>
        <AlertDialogContent>
          <AlertDialogTitle>{label}</AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $[archived ? 'record.restoreHelp' : 'record.archiveHelp'])}
          </AlertDialogDescription>
          <AlertDialogFooter>
            <AlertDialogCancel>
              <XIcon aria-hidden="true" />
              {common(($) => $['actions.cancel'])}
            </AlertDialogCancel>
            <AlertDialogAction
              disabled={pending}
              onClick={() => {
                setOpen(false);
                onConfirm();
              }}
            >
              <Icon aria-hidden="true" />
              {label}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </>
  );
}
