import { useId, useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { timeReportingQueryKey } from '@umbrine/time-reporting-work';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { projectsApi } from './api';
import { useProjectReviewerCandidates } from './useProjectReviewer';

export function ProjectOvertimeApprover({
  organizationSlug,
  projectId,
}: {
  organizationSlug: string;
  projectId: string;
}) {
  const { t } = useTranslation('timeReporting');
  const titleId = useId();
  const { t: projects } = useTranslation('projects');
  const { user } = useAccount();
  const client = useQueryClient();
  const queryKey = ['project-overtime-approver', user.id, organizationSlug, projectId];
  const settings = useQuery({
    queryKey,
    queryFn: () => projectsApi.overtimeApprover(organizationSlug, projectId),
    meta: { errorDisplay: 'inline' },
  });
  const people = useProjectReviewerCandidates(organizationSlug);
  const [editor, setEditor] = useState<{ expected: string | null }>();
  const save = useMutation({
    mutationFn: ({
      personId,
      expectedPersonId,
    }: {
      personId: string | null;
      expectedPersonId: string | null;
    }) =>
      projectsApi.configureOvertimeApprover(organizationSlug, projectId, {
        personId,
        expectedPersonId,
      }),
    onSuccess: (approver) => {
      client.setQueryData(queryKey, approver);
      return client.invalidateQueries({
        queryKey: timeReportingQueryKey(user.id, organizationSlug),
      });
    },
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { personId: '' },
    onSubmit: async ({ value }) => {
      if (!editor) return;
      try {
        await save.mutateAsync({
          personId: value.personId || null,
          expectedPersonId: editor.expected,
        });
        form.reset();
        setEditor(undefined);
      } catch {
        // Keep the selected person available while the error is displayed.
      }
    },
  });
  const personId = useSelector(form.store, (state) => state.values.personId);
  useUnsavedChanges(Boolean(editor && personId !== (editor.expected ?? '')) || save.isPending);

  return (
    <section aria-labelledby={titleId} className="grid gap-3 border-t border-border pt-4">
      <div className="grid gap-1">
        <h2 id={titleId} className="m-0 text-base font-semibold">
          {t(($) => $.overtimeApprover)}
        </h2>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.overtimeApproverHelp)}</p>
      </div>
      <QueryContent state={settings} loading={t(($) => $.overtimeLoading)}>
        {({ personId: current }) => (
          <QueryContent state={people} loading={projects(($) => $.loadingPeople)}>
            {(candidates) => (
              <>
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <p className="m-0 font-medium">
                    {current
                      ? (candidates.find((person) => person.id === current)?.displayName ??
                        projects(($) => $.unavailablePerson))
                      : t(($) => $.noOvertimeApprover)}
                  </p>
                  <Button
                    size="sm"
                    variant="outline"
                    onClick={() => {
                      form.reset({ personId: current ?? '' });
                      save.reset();
                      setEditor({ expected: current });
                    }}
                  >
                    {t(($) => $.changeOvertimeApprover)}
                  </Button>
                </div>
                {editor && (
                  <RecordPanel
                    title={t(($) => $.changeOvertimeApprover)}
                    busy={save.isPending}
                    onClose={() => setEditor(undefined)}
                  >
                    <form
                      className="grid gap-4"
                      onSubmit={(event) => {
                        event.preventDefault();
                        void form.handleSubmit();
                      }}
                    >
                      <form.Field name="personId">
                        {(field) => (
                          <FieldSelect
                            label={t(($) => $.overtimeApprover)}
                            labelSize="sm"
                            value={field.state.value}
                            onChange={field.handleChange}
                            options={[
                              { value: '', label: t(($) => $.noOvertimeApprover) },
                              ...candidates.map((person) => ({
                                value: person.id,
                                label: projects(($) => $.personWithAddress, {
                                  person: person.displayName,
                                  address: person.slug,
                                }),
                              })),
                            ]}
                            disabled={save.isPending}
                          />
                        )}
                      </form.Field>
                      <ErrorMessage error={save.error} />
                      <Button
                        type="submit"
                        className="w-fit"
                        disabled={personId === (editor.expected ?? '') || save.isPending}
                      >
                        {t(($) => $.saveOvertimeApprover)}
                      </Button>
                    </form>
                  </RecordPanel>
                )}
              </>
            )}
          </QueryContent>
        )}
      </QueryContent>
    </section>
  );
}
