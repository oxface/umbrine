import { ContextHelp } from '@umbrine/app-shell/help';
import { RefreshCwIcon, PlusIcon, XIcon, Trash2Icon } from 'lucide-react';
import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChangesController } from '@umbrine/ui/components/unsaved-changes';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogCancel,
  AlertDialogAction,
} from '@umbrine/ui/components/alert-dialog';
import { api, type Tag } from './api';
import { useFrameworkPermissions } from './useFrameworkPermissions';
import { TagForm } from './TagForm';
import { TagCollection } from './TagCollection';

export function TagsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('growth');
  const permissions = useFrameworkPermissions(organizationSlug);
  const client = useQueryClient();
  const { confirm } = useUnsavedChangesController();
  const [editing, setEditing] = useState<'new' | Tag | null>(null);
  const [deleting, setDeleting] = useState<Tag | null>(null);
  const key = ['growth-tags', permissions.userId, organizationSlug];
  const query = useQuery({
    queryKey: key,
    queryFn: () => api.tags(organizationSlug),
    enabled: permissions.view,
    meta: { errorDisplay: 'inline' },
  });
  const refresh = async () => {
    await Promise.all([
      client.invalidateQueries({ queryKey: key }),
      client.invalidateQueries({
        queryKey: ['growth-skills', permissions.userId, organizationSlug],
      }),
      client.invalidateQueries({
        queryKey: ['growth-skill', permissions.userId, organizationSlug],
      }),
      client.invalidateQueries({
        queryKey: ['growth-skill-history', permissions.userId, organizationSlug],
      }),
    ]);
  };
  const selected = editing && editing !== 'new' ? editing : undefined;
  const tag = selected
    ? (query.data?.find((item) => item.id === selected.id) ?? selected)
    : undefined;
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1>{t(($) => $.tags)}</h1>
            <ContextHelp label={t(($) => $.tags)} article="growth/framework" section="tags" />
          </div>
          <p>{t(($) => $.tagsDescription)}</p>
        </div>
        {permissions.view && (
          <div className="flex flex-wrap gap-2">
            <Button
              variant="outline"
              disabled={editing !== null || deleting !== null || query.isFetching}
              onClick={() => {
                void refresh();
              }}
            >
              <RefreshCwIcon aria-hidden="true" />
              {t(($) => $.refreshTags)}
            </Button>
            {permissions.maintain && (
              <Button
                disabled={editing !== null || deleting !== null}
                onClick={() => setEditing('new')}
              >
                <PlusIcon aria-hidden="true" />
                {t(($) => $.newTag)}
              </Button>
            )}
          </div>
        )}
      </div>
      <ErrorMessage error={permissions.query.error ?? query.error} />
      {!permissions.query.isPending && !permissions.view && !permissions.query.error && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {permissions.maintain && editing !== null && (
        <RecordPanel title={tag?.name ?? t(($) => $.newTag)} onClose={() => setEditing(null)}>
          <TagForm
            key={`${permissions.userId}:${organizationSlug}:${selected?.id ?? 'new'}`}
            organizationSlug={organizationSlug}
            tag={tag}
            onSaved={async () => {
              await refresh();
              setEditing(null);
            }}
            onCancel={() => {
              void confirm().then((accepted) => {
                if (accepted) setEditing(null);
              });
            }}
          />
        </RecordPanel>
      )}
      {permissions.maintain &&
        selected &&
        query.data &&
        !query.data.some((item) => item.id === selected.id) && <p>{t(($) => $.tagUnavailable)}</p>}
      {permissions.view && query.isPending && <p role="status">{t(($) => $.loading)}</p>}
      {permissions.view && query.data && (
        <TagCollection
          tags={query.data}
          maintain={permissions.maintain}
          disabled={editing !== null || deleting !== null}
          onEdit={setEditing}
          onDelete={setDeleting}
        />
      )}
      {permissions.maintain && deleting && (
        <DeleteTag
          key={deleting.id}
          organizationSlug={organizationSlug}
          tag={deleting}
          onClose={() => setDeleting(null)}
          onDeleted={refresh}
        />
      )}
    </div>
  );
}

function DeleteTag({
  organizationSlug,
  tag,
  onClose,
  onDeleted,
}: {
  organizationSlug: string;
  tag: Tag;
  onClose: () => void;
  onDeleted: () => Promise<unknown>;
}) {
  const { t } = useTranslation('growth');
  const remove = useMutation({
    mutationFn: () => api.deleteTag(organizationSlug, tag),
    onSuccess: async () => {
      await onDeleted();
      onClose();
    },
    meta: { errorDisplay: 'inline' },
  });
  useUnsavedChanges(remove.isPending);
  return (
    <AlertDialog
      open
      onOpenChange={(open) => {
        if (!open && !remove.isPending) onClose();
      }}
    >
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{t(($) => $.deleteTagTitle)}</AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $.deleteTagHelp, { name: tag.name })}
          </AlertDialogDescription>
        </AlertDialogHeader>
        <ErrorMessage error={remove.error} />
        <AlertDialogFooter>
          <AlertDialogCancel disabled={remove.isPending}>
            <XIcon aria-hidden="true" />
            {t(($) => $.cancel)}
          </AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={remove.isPending}
            onClick={(event) => {
              event.preventDefault();
              remove.mutate();
            }}
          >
            <Trash2Icon aria-hidden="true" />
            {t(($) => $.confirmDeleteTag)}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
