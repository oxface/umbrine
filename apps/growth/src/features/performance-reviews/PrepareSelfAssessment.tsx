import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { FileInputIcon, XIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogAction,
  AlertDialogCancel,
} from '@umbrine/ui/components/alert-dialog';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { Review } from './api';

export function PrepareSelfAssessment({
  disabled,
  pending,
  error,
  onPrepare,
}: {
  disabled: boolean;
  pending: boolean;
  error: Error | null;
  onPrepare: () => Promise<Review>;
}) {
  const { t } = useTranslation('performanceReviews');
  const [open, setOpen] = useState(false);
  useUnsavedChanges(pending);
  return (
    <>
      <Button variant="outline" disabled={disabled || pending} onClick={() => setOpen(true)}>
        <FileInputIcon aria-hidden="true" />
        {t(($) => $.prepareSelf)}
      </Button>
      <AlertDialog
        open={open}
        onOpenChange={(value) => {
          if (!pending) setOpen(value);
        }}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t(($) => $.prepareSelf)}</AlertDialogTitle>
            <AlertDialogDescription>{t(($) => $.prepareSelfHelp)}</AlertDialogDescription>
          </AlertDialogHeader>
          <ErrorMessage error={error} />
          <AlertDialogFooter>
            <AlertDialogCancel disabled={pending}>
              <XIcon aria-hidden="true" />
              {t(($) => $.dismiss)}
            </AlertDialogCancel>
            <AlertDialogAction
              disabled={disabled || pending}
              onClick={(event) => {
                event.preventDefault();
                void onPrepare()
                  .then(() => setOpen(false))
                  .catch(() => {});
              }}
            >
              <FileInputIcon aria-hidden="true" />
              {t(($) => $.prepareSelf)}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </>
  );
}
