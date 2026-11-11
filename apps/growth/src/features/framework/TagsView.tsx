import { useForm, useSelector } from '@tanstack/react-form';
import { useEffect, useState } from 'react';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { api, type Tag } from './api';
import { useFrameworkPermissions } from './useFrameworkPermissions';
export function TagsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('growth');
  const permissions = useFrameworkPermissions(organizationSlug);
  const client = useQueryClient();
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
    ]);
  };
  return (
    <div className="space-y-6">
      <h1>{t(($) => $.tags)}</h1>
      <p>{t(($) => $.tagsDescription)}</p>
      <ErrorMessage error={permissions.query.error ?? query.error} />
      {!permissions.query.isPending && !permissions.view && !permissions.query.error && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {permissions.maintain && (
        <TagForm
          key={`${permissions.userId}:${organizationSlug}:new`}
          organizationSlug={organizationSlug}
          onSaved={refresh}
        />
      )}
      {permissions.view && query.isPending && <p role="status">{t(($) => $.loading)}</p>}
      <div className="grid gap-4 lg:grid-cols-2">
        {query.data?.map((tag) =>
          permissions.maintain ? (
            <TagForm
              key={`${permissions.userId}:${organizationSlug}:${tag.id}`}
              organizationSlug={organizationSlug}
              tag={tag}
              onSaved={refresh}
            />
          ) : (
            <Card key={tag.id}>
              <CardContent className="p-4">
                <h2 className="text-base">{tag.name}</h2>
                <p className="text-sm">{tag.group}</p>
              </CardContent>
            </Card>
          ),
        )}
      </div>
    </div>
  );
}
function TagForm({
  organizationSlug,
  tag,
  onSaved,
}: {
  organizationSlug: string;
  tag?: Tag;
  onSaved: () => Promise<unknown>;
}) {
  const { t } = useTranslation('growth');
  const [observed, setObserved] = useState(tag);
  const [replacement, setReplacement] = useState({
    name: observed?.name ?? '',
    group: observed?.group ?? '',
  });
  const form = useForm({
    defaultValues: replacement,
    onSubmit: ({ value }) => save.mutate(value),
  });
  useEffect(() => {
    form.reset(replacement);
  }, [form, replacement]);
  const values = useSelector(form.store, (state) => state.values);
  const dirty = values.name !== (observed?.name ?? '') || values.group !== (observed?.group ?? '');
  const replace = (result: Tag) => {
    setObserved(result);
    setReplacement({ name: result.name, group: result.group });
  };
  const save = useMutation({
    mutationFn: (values: { name: string; group: string }) =>
      observed
        ? api.saveTag(organizationSlug, { ...observed, ...values })
        : api.createTag(organizationSlug, values.name, values.group),
    onSuccess: async (result) => {
      if (observed) replace(result);
      else form.reset();
      await onSaved();
    },
    meta: { errorDisplay: 'inline' },
  });
  const reload = useMutation({
    mutationFn: () => api.tags(organizationSlug),
    onSuccess: (tags) => {
      const fresh = tags.find((item) => item.id === observed?.id);
      if (fresh) {
        replace(fresh);
        save.reset();
      }
    },
    meta: { errorDisplay: 'inline' },
  });
  const pending = save.isPending || reload.isPending;
  if (tag && observed && BigInt(tag.version) > BigInt(observed.version) && !dirty && !pending) {
    setObserved(tag);
    setReplacement({ name: tag.name, group: tag.group });
  }
  useUnsavedChanges(dirty || pending);
  return (
    <Card>
      <CardContent className="p-4">
        <form
          className="grid gap-4"
          onSubmit={(event) => {
            event.preventDefault();
            void form.handleSubmit();
          }}
        >
          <h2 className="text-base">{observed?.name ?? t(($) => $.newTag)}</h2>
          <ErrorMessage error={save.error ?? reload.error} />
          <form.Field name="name">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.tagName)}
                maxLength={100}
                disabled={pending}
              />
            )}
          </form.Field>
          <form.Field name="group">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.group)}
                maxLength={100}
                disabled={pending}
              />
            )}
          </form.Field>
          <Button type="submit" className="justify-self-start" disabled={pending}>
            {t(($) => (tag ? $.saveTag : $.newTag))}
          </Button>
          {observed && save.error && (
            <Button
              type="button"
              variant="outline"
              disabled={pending}
              onClick={() => reload.mutate()}
            >
              {t(($) => $.reload)}
            </Button>
          )}
        </form>
      </CardContent>
    </Card>
  );
}
