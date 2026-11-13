import { ArchiveIcon, RotateCcwIcon, Trash2Icon, XIcon } from 'lucide-react';
import { useMutation } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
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
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { api, type Skill } from './api';
export type SkillLifecycleTarget = {
  slug: string;
  name: string;
  version: Skill['version'];
  publishedRevision: number | string | null;
  isArchived: boolean;
};
export function SkillLifecycleDialog({
  organizationSlug,
  record,
  onClose,
  onChanged,
}: {
  organizationSlug: string;
  record: SkillLifecycleTarget;
  onClose: () => void;
  onChanged: () => Promise<unknown>;
}) {
  const { t } = useTranslation('growth');
  const kind = record.isArchived
    ? 'restore'
    : record.publishedRevision === null
      ? 'delete'
      : 'archive';
  const action = useMutation({
    mutationFn: () =>
      kind === 'delete'
        ? api.deleteSkill(organizationSlug, record.slug, record.version)
        : kind === 'archive'
          ? api.archiveSkill(organizationSlug, record.slug, record.version)
          : api.restoreSkill(organizationSlug, record.slug, record.version),
    onSuccess: async () => {
      await onChanged();
      onClose();
    },
    meta: { errorDisplay: 'inline' },
  });
  useUnsavedChanges(action.isPending);
  return (
    <AlertDialog
      open
      onOpenChange={(open) => {
        if (!open && !action.isPending) onClose();
      }}
    >
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{t(($) => $[`${kind}SkillTitle`])}</AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $[`${kind}SkillHelp`], { name: record.name })}
          </AlertDialogDescription>
        </AlertDialogHeader>
        <ErrorMessage error={action.error} />
        <AlertDialogFooter>
          <AlertDialogCancel disabled={action.isPending}>
            <XIcon aria-hidden="true" />
            {t(($) => $.cancel)}
          </AlertDialogCancel>
          <AlertDialogAction
            variant={kind === 'delete' ? 'destructive' : 'default'}
            disabled={action.isPending}
            onClick={(event) => {
              event.preventDefault();
              action.mutate();
            }}
          >
            {kind === 'restore' ? (
              <RotateCcwIcon aria-hidden="true" />
            ) : kind === 'delete' ? (
              <Trash2Icon aria-hidden="true" />
            ) : (
              <ArchiveIcon aria-hidden="true" />
            )}
            {t(($) => $[`${kind}Skill`])}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
