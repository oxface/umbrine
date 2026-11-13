import { RefreshCwIcon, XIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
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
import type { OpeningBlueprintEditor } from './useOpeningBlueprintEditor';
export function OpeningBlueprintReload({ editor }: { editor: OpeningBlueprintEditor }) {
  const [open, setOpen] = useState(false);
  const { t } = useTranslation('hiring');
  const { t: common } = useTranslation('common');
  if (!editor.dirty && !editor.save.error && !editor.reload.error) return null;
  return (
    <>
      <Button variant="outline" size="sm" disabled={editor.pending} onClick={() => setOpen(true)}>
        <RefreshCwIcon aria-hidden="true" />
        {t(($) => $['blueprint.reload'])}
      </Button>
      <AlertDialog open={open} onOpenChange={setOpen}>
        <AlertDialogContent>
          <AlertDialogTitle>{t(($) => $['blueprint.reload'])}</AlertDialogTitle>
          <AlertDialogDescription>{t(($) => $['blueprint.reloadHelp'])}</AlertDialogDescription>
          <AlertDialogFooter>
            <AlertDialogCancel>
              <XIcon aria-hidden="true" />
              {common(($) => $['actions.cancel'])}
            </AlertDialogCancel>
            <AlertDialogAction
              disabled={editor.pending}
              onClick={() => {
                setOpen(false);
                editor.reload.mutate();
              }}
            >
              <RefreshCwIcon aria-hidden="true" />
              {t(($) => $['blueprint.reload'])}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </>
  );
}
