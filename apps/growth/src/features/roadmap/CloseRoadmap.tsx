import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { ArchiveIcon, XIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges, useHasUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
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
import { roadmapApi, type Plan } from './api';

export function CloseRoadmap({
  organizationSlug,
  userId,
  roadmap,
  disabled,
}: {
  organizationSlug: string;
  userId: string;
  roadmap: Plan;
  disabled: boolean;
}) {
  const { t } = useTranslation('roadmap');
  const unsaved = useHasUnsavedChanges();
  const [open, setOpen] = useState(false);
  const client = useQueryClient();
  const close = useMutation({
    mutationFn: () => roadmapApi.close(organizationSlug, roadmap),
    onSuccess: async () => {
      setOpen(false);
      await Promise.all([
        client.invalidateQueries({
          queryKey: ['growth-roadmap-workspace', userId, organizationSlug],
        }),
        client.invalidateQueries({ queryKey: ['growth-roadmaps', userId, organizationSlug] }),
        client.invalidateQueries({ queryKey: ['growth-review-work', userId, organizationSlug] }),
      ]);
    },
    meta: { errorDisplay: 'inline' },
  });
  useUnsavedChanges(close.isPending);
  return (
    <>
      <Button
        variant="outline"
        disabled={disabled || unsaved || close.isPending}
        onClick={() => {
          close.reset();
          setOpen(true);
        }}
      >
        <ArchiveIcon aria-hidden="true" />
        {t(($) => $.closeRoadmap)}
      </Button>
      <AlertDialog
        open={open}
        onOpenChange={(value) => {
          if (!close.isPending) setOpen(value);
        }}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t(($) => $.closeRoadmapTitle)}</AlertDialogTitle>
            <AlertDialogDescription>{t(($) => $.closeRoadmapHelp)}</AlertDialogDescription>
          </AlertDialogHeader>
          <ErrorMessage error={close.error} />
          <AlertDialogFooter>
            <AlertDialogCancel disabled={close.isPending}>
              <XIcon aria-hidden="true" />
              {t(($) => $.keepRoadmap)}
            </AlertDialogCancel>
            <AlertDialogAction
              disabled={disabled || unsaved || close.isPending}
              onClick={(event) => {
                event.preventDefault();
                close.mutate();
              }}
            >
              <ArchiveIcon aria-hidden="true" />
              {t(($) => $.closeRoadmap)}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </>
  );
}
