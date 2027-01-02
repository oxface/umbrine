import { SaveIcon, XIcon, RefreshCwIcon } from 'lucide-react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useLayoutEffect, useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { api, type Tag } from './api';
export function TagForm({
  organizationSlug,
  tag,
  onSaved,
  onCancel,
}: {
  organizationSlug: string;
  tag?: Tag;
  onSaved: () => Promise<unknown>;
  onCancel: () => void;
}) {
  const { t } = useTranslation('growth');
  const [observed, setObserved] = useState(tag);
  const [replacement, setReplacement] = useState({
    name: observed?.name ?? '',
    group: observed?.group ?? '',
  });
  const form = useForm({
    defaultValues: replacement,
    onSubmit: ({ value }) => {
      if (!save.isPending && !reload.isPending) save.mutate(value);
    },
  });
  useLayoutEffect(() => {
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
    mutationFn: async () => {
      const fresh = (await api.tags(organizationSlug)).find((item) => item.id === observed?.id);
      if (!fresh) throw new Error(t(($) => $.tagUnavailable));
      return fresh;
    },
    onSuccess: (fresh) => {
      replace(fresh);
      save.reset();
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
          <ErrorMessage error={reload.error ?? save.error} />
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
          <p className="text-sm text-muted-foreground">{t(($) => $.tagGroupHelp)}</p>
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
            <SaveIcon aria-hidden="true" />
            {t(($) => (tag ? $.saveTag : $.newTag))}
          </Button>
          <Button type="button" variant="outline" disabled={pending} onClick={onCancel}>
            <XIcon aria-hidden="true" />
            {t(($) => $.cancel)}
          </Button>
          {observed && save.error && (
            <Button
              type="button"
              variant="outline"
              disabled={pending}
              onClick={() => reload.mutate()}
            >
              <RefreshCwIcon aria-hidden="true" />
              {t(($) => $.reload)}
            </Button>
          )}
        </form>
      </CardContent>
    </Card>
  );
}
