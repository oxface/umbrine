import { useState } from 'react';
import { PencilIcon } from 'lucide-react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { projectsApi } from './api';
import { candidateOptions } from './candidate-options';
import { useProjectReviewerCandidates } from './useProjectReviewer';

export function ProjectManager({
  organizationSlug,
  projectId,
}: {
  organizationSlug: string;
  projectId: string;
}) {
  const { t } = useTranslation('projects');
  const { user } = useAccount();
  const client = useQueryClient();
  const key = ['project-manager', user.id, organizationSlug, projectId];
  const manager = useQuery({
    queryKey: key,
    queryFn: () => projectsApi.manager(organizationSlug, projectId),
    retry: false,
    meta: { errorDisplay: 'inline' },
  });
  const people = useProjectReviewerCandidates(organizationSlug);
  const [expected, setExpected] = useState<string | null>();
  const save = useMutation({
    mutationFn: (personId: string | null) =>
      projectsApi.configureManager(organizationSlug, projectId, {
        personId,
        expectedPersonId: expected ?? null,
      }),
    onSuccess: async (value) => {
      await client.cancelQueries({ queryKey: key });
      client.setQueryData(key, value);
      setExpected(undefined);
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409) {
        return client.invalidateQueries({ queryKey: key });
      }
    },
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { personId: '' },
    onSubmit: async ({ value }) => {
      if (expected === undefined) return;
      try {
        await save.mutateAsync(value.personId || null);
      } catch {
        // Keep the selected person visible alongside the error.
      }
    },
  });
  const selected = useSelector(form.store, (state) => state.values.personId);
  const dirty = expected !== undefined && selected !== (expected ?? '');
  useUnsavedChanges(dirty || save.isPending);

  return (
    <section
      aria-label={t(($) => $.projectManager)}
      className="grid gap-2 border-t border-border pt-4"
    >
      <h2 className="m-0 text-base font-semibold">{t(($) => $.projectManager)}</h2>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $.projectManagerHelp)}</p>
      <QueryContent state={manager} loading={t(($) => $.loadingProjectManager)}>
        {({ personId }) => (
          <QueryContent state={people} loading={t(($) => $.loadingPeople)}>
            {(candidates) => {
              const options = candidateOptions(candidates, ({ displayName, slug }) =>
                t(($) => $.personWithAddress, { person: displayName, address: slug }),
              );
              const unassigned = t(($) => $.noProjectManager);
              return (
                <>
                  <div className="flex flex-wrap items-center justify-between gap-3">
                    <p className="m-0 font-medium">
                      {personId
                        ? (options.find((option) => option.value === personId)?.label ??
                          t(($) => $.unavailablePerson))
                        : unassigned}
                    </p>
                    <Button
                      size="sm"
                      variant="outline"
                      onClick={() => {
                        save.reset();
                        form.reset({ personId: personId ?? '' });
                        setExpected(personId ?? null);
                      }}
                    >
                      <PencilIcon aria-hidden="true" />
                      {t(($) => $.changeProjectManager)}
                    </Button>
                  </div>
                  {expected !== undefined && (
                    <RecordPanel
                      title={t(($) => $.changeProjectManager)}
                      busy={save.isPending}
                      onClose={() => setExpected(undefined)}
                    >
                      <form
                        className="grid gap-4"
                        onSubmit={(event) => {
                          event.preventDefault();
                          if (dirty && !save.isPending) void form.handleSubmit();
                        }}
                      >
                        <form.Field name="personId">
                          {(field) => (
                            <FieldSelect
                              label={t(($) => $.projectManager)}
                              value={field.state.value}
                              options={[{ value: '', label: unassigned }, ...options]}
                              onChange={field.handleChange}
                              disabled={save.isPending}
                            />
                          )}
                        </form.Field>
                        <ErrorMessage error={save.error} />
                        <Button type="submit" className="w-fit" disabled={!dirty || save.isPending}>
                          {t(($) => $.saveProjectManager)}
                        </Button>
                      </form>
                    </RecordPanel>
                  )}
                </>
              );
            }}
          </QueryContent>
        )}
      </QueryContent>
    </section>
  );
}
