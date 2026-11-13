import { RefreshCwIcon, XIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { SaveStatus } from '@umbrine/ui/components/save-status';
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
export function HiringSaveControls({
  dirty,
  pending,
  editable = true,
  error,
  onDiscard,
  onRetry,
  savedLabel,
}: {
  dirty: boolean;
  pending: boolean;
  editable?: boolean;
  error: unknown;
  onDiscard: () => void;
  onRetry: () => void;
  savedLabel?: string;
}) {
  const [open, setOpen] = useState(false);
  const { t } = useTranslation('hiring');
  const { t: common } = useTranslation('common');
  return (
    <div className="flex flex-wrap items-center gap-2">
      <SaveStatus
        state={error ? 'error' : pending ? 'saving' : dirty ? 'unsaved' : 'saved'}
        label={!error && !pending && !dirty ? savedLabel : undefined}
      />
      {!!error && (
        <Button variant="outline" size="sm" disabled={pending || !editable} onClick={onRetry}>
          <RefreshCwIcon aria-hidden="true" />
          {t(($) => $['saveAgain'])}
        </Button>
      )}
      {(dirty || !!error) && (
        <Button variant="outline" size="sm" disabled={pending} onClick={() => setOpen(true)}>
          <XIcon aria-hidden="true" />
          {t(($) => $['record.discard'])}
        </Button>
      )}
      <AlertDialog open={open} onOpenChange={setOpen}>
        <AlertDialogContent>
          <AlertDialogTitle>{t(($) => $['record.discard'])}</AlertDialogTitle>
          <AlertDialogDescription>{t(($) => $['record.discardHelp'])}</AlertDialogDescription>
          <AlertDialogFooter>
            <AlertDialogCancel>
              <XIcon aria-hidden="true" />
              {common(($) => $['actions.cancel'])}
            </AlertDialogCancel>
            <AlertDialogAction
              onClick={() => {
                setOpen(false);
                onDiscard();
              }}
            >
              <XIcon aria-hidden="true" />
              {t(($) => $['record.discard'])}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}
