import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { ApiError } from '@umbrine/api-client';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { AssessorEvidencePicker } from './AssessorEvidencePicker';
import { AssessorCapabilityPicker } from './AssessorCapabilityPicker';
import { capabilityApi, type CapabilityProfile } from './api';

export function AssessorCapabilitiesView({ organizationSlug }: { organizationSlug: string }) {
  const { user } = useAccount();
  const { t } = useTranslation('growth');
  const query = useQuery({
    queryKey: ['growth-assessor-capabilities', user.id, organizationSlug],
    queryFn: () => capabilityApi.own(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <PageLayout>
      <div className="flex items-center gap-2">
        <h1 className="m-0">{t(($) => $.assessorCapabilities)}</h1>
        <ContextHelp
          article="growth/performance-reviews"
          section="assessor-capabilities"
          label={t(($) => $.assessorCapabilities)}
        />
      </div>
      <p className="m-0 max-w-prose text-sm text-muted-foreground">{t(($) => $.capabilityHelp)}</p>
      <QueryContent state={query} loading={t(($) => $.capabilitiesLoading)}>
        {(record) => (
          <CapabilityEditor
            key={`${user.id}:${organizationSlug}`}
            record={record}
            userId={user.id}
            organizationSlug={organizationSlug}
          />
        )}
      </QueryContent>
    </PageLayout>
  );
}

function CapabilityEditor({
  record,
  userId,
  organizationSlug,
}: {
  record: CapabilityProfile;
  userId: string;
  organizationSlug: string;
}) {
  const { t } = useTranslation('growth');
  const cache = useQueryClient();
  const [version, setVersion] = useState(record.version);
  const key = ['growth-assessor-capabilities', userId, organizationSlug];
  const save = useMutation({
    mutationFn: (selection: Pick<CapabilityProfile, 'skills' | 'taggedAreas' | 'evidence'>) =>
      capabilityApi.save(organizationSlug, {
        expectedVersion: version,
        skillIds: selection.skills.map(({ id }) => id),
        tagIds: selection.taggedAreas.map(({ id }) => id),
        evidence: selection.evidence.map(({ reference }) => reference),
      }),
    onSuccess: (updated) => {
      setVersion(updated.version);
      form.reset({
        skills: updated.skills,
        taggedAreas: updated.taggedAreas,
        evidence: updated.evidence,
      });
      cache.setQueryData(key, updated);
      void cache.invalidateQueries({
        queryKey: ['growth-assessor-coverage', userId, organizationSlug],
      });
    },
    meta: { errorDisplay: 'inline' },
  });
  const reload = useMutation({
    mutationFn: () => capabilityApi.own(organizationSlug),
    onSuccess: (latest) => {
      save.reset();
      setVersion(latest.version);
      form.reset({
        skills: latest.skills,
        taggedAreas: latest.taggedAreas,
        evidence: latest.evidence,
      });
      cache.setQueryData(key, latest);
    },
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: {
      skills: record.skills,
      taggedAreas: record.taggedAreas,
      evidence: record.evidence,
    },
    onSubmit: async ({ value }) => {
      await save.mutateAsync(value).catch(() => undefined);
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const busy = save.isPending || reload.isPending;
  const stale = save.error instanceof ApiError && save.error.status === 409;
  useUnsavedChanges(dirty || busy);

  return (
    <form
      className="grid gap-5 rounded-lg border border-border p-4 sm:p-5"
      onSubmit={(event) => {
        event.preventDefault();
        void form.handleSubmit();
      }}
    >
      <div className="grid items-start gap-5 sm:grid-cols-2">
        <form.Field name="skills">
          {(field) => (
            <AssessorCapabilityPicker
              organizationSlug={organizationSlug}
              userId={userId}
              kind="Skill"
              selected={field.state.value}
              disabled={busy}
              onChange={field.handleChange}
            />
          )}
        </form.Field>
        <form.Field name="taggedAreas">
          {(field) => (
            <AssessorCapabilityPicker
              organizationSlug={organizationSlug}
              userId={userId}
              kind="Tag"
              selected={field.state.value}
              disabled={busy}
              onChange={field.handleChange}
            />
          )}
        </form.Field>
      </div>
      <form.Field name="evidence">
        {(field) => (
          <AssessorEvidencePicker
            organizationSlug={organizationSlug}
            userId={userId}
            selected={field.state.value}
            disabled={busy}
            onChange={field.handleChange}
          />
        )}
      </form.Field>
      <ErrorMessage error={reload.error ?? save.error} />
      <div className="flex flex-wrap items-center gap-3">
        <Button type="submit" disabled={!dirty || busy || stale}>
          {t(($) => $.saveCapabilities)}
        </Button>
        {stale && (
          <Button variant="outline" type="button" disabled={busy} onClick={() => reload.mutate()}>
            {t(($) => $.reloadCapabilities)}
          </Button>
        )}
        {save.isSuccess && !dirty && (
          <SaveStatus state="saved" label={t(($) => $.capabilitiesSaved)} />
        )}
      </div>
    </form>
  );
}
