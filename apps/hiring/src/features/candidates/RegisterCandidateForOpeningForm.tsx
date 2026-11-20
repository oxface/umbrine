import { PlusIcon } from 'lucide-react';
import { useEffect } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { considerationsApi } from '../considerations/api';
import { CandidateIdentityMatches } from './CandidateIdentityMatches';

export function RegisterCandidateForOpeningForm({
  organizationSlug,
  openingSlug,
  onDirtyChange,
}: {
  organizationSlug: string;
  openingSlug: string;
  onDirtyChange: (dirty: boolean) => void;
}) {
  const { t } = useTranslation('hiring');
  const navigate = useNavigate();
  const form = useForm({
    defaultValues: {
      profile: { name: '', email: '', externalSystem: '', externalReference: '' },
      sources: { cvText: '', backgroundNotes: '' },
      includeBackgroundNotes: false,
    },
    onSubmit: ({ value }) => {
      create.mutate({ openingSlug, ...value });
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const create = useMutation({
    mutationFn: (body: Parameters<typeof considerationsApi.registerCandidate>[1]) =>
      considerationsApi.registerCandidate(organizationSlug, body),
    meta: { errorDisplay: 'inline', activity: 'work' },
  });
  const reuse = useMutation({
    mutationFn: (candidateSlug: string) =>
      considerationsApi.create(organizationSlug, {
        candidateSlug,
        openingSlug,
        includeBackgroundNotes: values.includeBackgroundNotes,
      }),
    meta: { errorDisplay: 'inline', activity: 'work' },
  });
  const created = create.data ?? reuse.data;
  const dirty =
    !created &&
    Object.values(values.profile)
      .concat(Object.values(values.sources))
      .some((value) => !!value);
  useUnsavedChanges(dirty);
  useEffect(() => {
    onDirtyChange(dirty);
  }, [dirty, onDirtyChange]);
  useEffect(() => {
    if (created)
      void navigate({
        to: '/organizations/$organizationSlug/considerations/$considerationSlug',
        params: { organizationSlug, considerationSlug: created.slug },
        search: { from: 'opening' },
      });
  }, [created, navigate, organizationSlug]);
  const pending = create.isPending || reuse.isPending;
  return (
    <form
      className="grid gap-5"
      onSubmit={(event) => {
        event.preventDefault();
        void form.handleSubmit();
      }}
    >
      <form.Field
        name="profile.name"
        validators={{
          onChange: ({ value }) =>
            value.trim() ? undefined : t(($) => $['candidate.nameRequired']),
        }}
      >
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['candidate.name'])}
            disabled={pending}
            maxLength={200}
          />
        )}
      </form.Field>
      <form.Field name="profile.email">
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['candidate.email'])}
            disabled={pending}
            maxLength={320}
          />
        )}
      </form.Field>
      <form.Field name="profile.externalSystem">
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['candidate.externalSystem'])}
            disabled={pending}
            maxLength={100}
          />
        )}
      </form.Field>
      <form.Field name="profile.externalReference">
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['candidate.external'])}
            disabled={pending}
            maxLength={2000}
          />
        )}
      </form.Field>
      <CandidateIdentityMatches
        organizationSlug={organizationSlug}
        identity={values.profile}
        onReuse={(slug) => reuse.mutate(slug)}
        disabled={pending}
      />
      <form.Field name="sources.cvText">
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['cases.cv'])}
            rows={8}
            maxLength={250000}
            disabled={pending}
          />
        )}
      </form.Field>
      <form.Field name="sources.backgroundNotes">
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['candidate.backgroundNotes'])}
            description={t(($) => $['candidate.backgroundNotesHelp'])}
            rows={4}
            maxLength={128000}
            disabled={pending}
          />
        )}
      </form.Field>
      <form.Field name="includeBackgroundNotes">
        {(field) => (
          <label className="flex items-center gap-2 text-sm">
            <Checkbox
              checked={field.state.value}
              onCheckedChange={(value) => field.handleChange(value === true)}
              disabled={pending}
            />
            {t(($) => $['cases.includeBackgroundNotes'])}
          </label>
        )}
      </form.Field>
      <ErrorMessage error={create.error ?? reuse.error} />
      <Button
        className="justify-self-start"
        type="submit"
        disabled={pending || !values.profile.name.trim()}
      >
        <PlusIcon aria-hidden="true" />
        {t(($) => $['cases.createCandidateAndAdd'])}
      </Button>
    </form>
  );
}
