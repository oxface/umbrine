import { useState } from 'react';
import { useNavigate, Link } from '@tanstack/react-router';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useForm } from '@tanstack/react-form';
import {
  MoreHorizontalIcon,
  Trash2Icon,
  RotateCcwIcon,
  EyeOffIcon,
  ListFilterIcon,
  XIcon,
  BanIcon,
} from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  DropdownMenu,
  DropdownMenuTrigger,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
} from '@umbrine/ui/components/dropdown-menu';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogCancel,
  AlertDialogAction,
} from '@umbrine/ui/components/alert-dialog';
import { api } from '../api';
import type { InterviewContentEditor } from './useInterviewContentEditor';

export function InterviewContentActions({
  organizationSlug,
  editor,
  canMaintain,
}: {
  organizationSlug: string;
  editor: InterviewContentEditor;
  canMaintain: boolean;
}) {
  const { t } = useTranslation('hiring');
  const { t: common } = useTranslation('common');
  const account = useAccount();
  const client = useQueryClient();
  const navigate = useNavigate();
  const [removing, setRemoving] = useState(false);
  const [excluding, setExcluding] = useState(false);
  const form = useForm({ defaultValues: { reason: '' } });
  const item = editor.record;
  const invalidate = () =>
    Promise.all([
      client.invalidateQueries({
        queryKey: ['interview-content-list', account.user.id, organizationSlug],
      }),
      client.invalidateQueries({
        queryKey: ['interview-content-exclusions', account.user.id, organizationSlug],
      }),
    ]);
  const remove = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => api.remove(organizationSlug, item.slug, item.version),
    onSuccess: async (result) => {
      setRemoving(false);
      await invalidate();
      if (result.kind === 'Deleted')
        await navigate({
          to: '/organizations/$organizationSlug/interview-content/all',
          params: { organizationSlug },
        });
      else await editor.replaceFromSavedRecord(await api.get(organizationSlug, item.slug));
    },
  });
  const restore = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => api.restore(organizationSlug, item.slug, item.version),
    onSuccess: async (record) => {
      await editor.replaceFromSavedRecord(record);
      await invalidate();
    },
  });
  const exclude = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      api.exclude(organizationSlug, item.slug, item.version, form.getFieldValue('reason')),
    onSuccess: async () => {
      setExcluding(false);
      form.reset();
      await editor.replaceFromSavedRecord(await api.get(organizationSlug, item.slug));
      await invalidate();
    },
  });
  const pending =
    editor.dirty || editor.pending || remove.isPending || restore.isPending || exclude.isPending;
  return (
    <>
      <div className="grid gap-3">
        <DropdownMenu>
          <DropdownMenuTrigger render={<Button variant="outline" disabled={pending} />}>
            <MoreHorizontalIcon aria-hidden="true" />
            {t(($) => $['content.actions'])}
          </DropdownMenuTrigger>
          <DropdownMenuContent align="end">
            {!item.isExcluded && (
              <DropdownMenuItem
                onClick={() => {
                  exclude.reset();
                  setExcluding(true);
                }}
              >
                <EyeOffIcon aria-hidden="true" />
                {t(($) => $['content.exclude'])}
              </DropdownMenuItem>
            )}
            <DropdownMenuItem
              render={
                <Link
                  to="/organizations/$organizationSlug/interview-content/exclusions"
                  params={{ organizationSlug }}
                />
              }
            >
              <ListFilterIcon aria-hidden="true" />
              {t(($) => $['content.exclusions'])}
            </DropdownMenuItem>
            {canMaintain && <DropdownMenuSeparator />}
            {canMaintain &&
              (item.isArchived ? (
                <DropdownMenuItem onClick={() => restore.mutate()}>
                  <RotateCcwIcon aria-hidden="true" />
                  {t(($) => $['content.restore'])}
                </DropdownMenuItem>
              ) : (
                <DropdownMenuItem
                  variant="destructive"
                  onClick={() => {
                    remove.reset();
                    setRemoving(true);
                  }}
                >
                  <Trash2Icon aria-hidden="true" />
                  {t(($) => $['content.remove'])}
                </DropdownMenuItem>
              ))}
          </DropdownMenuContent>
        </DropdownMenu>
        <ErrorMessage error={restore.error} />
      </div>
      <AlertDialog open={removing} onOpenChange={setRemoving}>
        <AlertDialogContent>
          <AlertDialogTitle>{t(($) => $['content.remove'])}</AlertDialogTitle>
          <AlertDialogDescription>{t(($) => $['content.removeHelp'])}</AlertDialogDescription>
          <ErrorMessage error={remove.error} />
          <AlertDialogFooter>
            <AlertDialogCancel disabled={remove.isPending}>
              <XIcon aria-hidden="true" />
              {common(($) => $['actions.cancel'])}
            </AlertDialogCancel>
            <AlertDialogAction
              variant="destructive"
              disabled={remove.isPending}
              onClick={() => remove.mutate()}
            >
              <Trash2Icon aria-hidden="true" />
              {t(($) => $['content.remove'])}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
      <AlertDialog open={excluding} onOpenChange={setExcluding}>
        <AlertDialogContent>
          <AlertDialogTitle>{t(($) => $['content.exclude'])}</AlertDialogTitle>
          <AlertDialogDescription>{t(($) => $['content.exclusionsHelp'])}</AlertDialogDescription>
          <form.Field name="reason">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $['content.exclusionReason'])}
                rows={3}
                maxLength={8000}
                disabled={exclude.isPending}
              />
            )}
          </form.Field>
          <ErrorMessage error={exclude.error} />
          <AlertDialogFooter>
            <AlertDialogCancel disabled={exclude.isPending}>
              <XIcon aria-hidden="true" />
              {common(($) => $['actions.cancel'])}
            </AlertDialogCancel>
            <AlertDialogAction disabled={exclude.isPending} onClick={() => exclude.mutate()}>
              <BanIcon aria-hidden="true" />
              {t(($) => $['content.exclude'])}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </>
  );
}
