import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArchiveIcon, XIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges, useHasUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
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
  const unfinished = useQuery({
    queryKey: ['growth-roadmap-archive-preview', userId, organizationSlug, roadmap.id],
    queryFn: async () => {
      const [planned, inProgress] = await Promise.all(
        ['planned', 'in-progress'].map((state) =>
          roadmapApi.objectives(organizationSlug, {
            roadmapId: roadmap.id,
            state,
            pageIndex: 0,
            pageSize: 1,
          }),
        ),
      );
      return Number(planned.totalCount) + Number(inProgress.totalCount);
    },
    enabled: open,
    meta: { errorDisplay: 'inline' },
  });
  const refresh = useRefreshPhase();
  const close = useMutation({
    mutationFn: () => roadmapApi.close(organizationSlug, roadmap),
    onMutate: refresh.newRun,
    onSuccess: async (_result, _variables, run) => {
      setOpen(false);
      refresh.enter(run);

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
  useUnsavedChanges(close.isPending && !refresh.isActive(close));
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
            <AlertDialogDescription>
              {t(($) => $.closeRoadmapHelp)}
              {unfinished.isSuccess && (
                <span className="mt-3 block">
                  {t(($) => $.unfinishedObjectives, { count: unfinished.data })}
                </span>
              )}
            </AlertDialogDescription>
          </AlertDialogHeader>
          <ErrorMessage error={close.error ?? unfinished.error} />
          <AlertDialogFooter>
            <AlertDialogCancel disabled={close.isPending}>
              <XIcon aria-hidden="true" />
              {t(($) => $.keepRoadmap)}
            </AlertDialogCancel>
            <AlertDialogAction
              disabled={disabled || unsaved || close.isPending || !unfinished.isSuccess}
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
