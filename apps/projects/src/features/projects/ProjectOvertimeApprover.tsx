import { useId, useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { timeReportingQueryKey } from '@umbrine/time-reporting-work';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
import { projectsApi, type ConfigureProjectOvertimeApprover } from './api';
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
  const [editor, setEditor] = useState<{
    expected: string | null;
    readmissionToApprove?: string | null;
  }>();
  const refresh = useRefreshPhase();
  const save = useMutation({
    mutationFn: (request: ConfigureProjectOvertimeApprover) =>
      projectsApi.configureOvertimeApprover(organizationSlug, projectId, request),
    onMutate: refresh.newRun,
    onSuccess: (approver, _request, run) => {
      client.setQueryData(queryKey, approver);
      refresh.enter(run);

      return client.invalidateQueries({
        queryKey: timeReportingQueryKey(user.id, organizationSlug),
      });
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409)
        return client.invalidateQueries({ queryKey });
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
          confirmReadmissionId:
            value.personId === editor.expected ? editor.readmissionToApprove : null,
        });
        form.reset();
        setEditor(undefined);
      } catch {
        // Keep the selected person available while the error is displayed.
      }
    },
  });
  const personId = useSelector(form.store, (state) => state.values.personId);
  const selectionChanged = Boolean(editor && personId !== (editor.expected ?? ''));
  const reapproving = Boolean(editor?.readmissionToApprove) && !selectionChanged;
  // The accepted selection stays visible, and disabled, until the refreshes end and the panel closes.
  useUnsavedChanges(!refresh.isActive(save) && (selectionChanged || save.isPending));

  return (
    <section aria-labelledby={titleId} className="grid gap-3 border-t border-border pt-4">
      <div className="grid gap-1">
        <h2 id={titleId} className="m-0 text-base font-semibold">
          {t(($) => $.overtimeApprover)}
        </h2>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.overtimeApproverHelp)}</p>
      </div>
      <QueryContent state={settings} loading={t(($) => $.overtimeLoading)}>
        {({ personId: current, readmissionToApprove }) => (
          <QueryContent state={people} loading={projects(($) => $.loadingPeople)}>
            {(candidates) => (
              <>
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <div>
                    <p className="m-0 font-medium">
                      {current
                        ? (candidates.find((person) => person.id === current)?.displayName ??
                          projects(($) => $.unavailablePerson))
                        : t(($) => $.noOvertimeApprover)}
                    </p>
                    {readmissionToApprove && (
                      <p className="m-0 text-sm text-muted-foreground">
                        {projects(($) => $.designationRequiresReapproval)}
                      </p>
                    )}
                  </div>
                  <Button
                    size="sm"
                    variant="outline"
                    onClick={() => {
                      form.reset({ personId: current ?? '' });
                      save.reset();
                      setEditor({ expected: current, readmissionToApprove });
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
                        disabled={(!selectionChanged && !reapproving) || save.isPending}
                      >
                        {t(($) =>
                          reapproving ? $.reapproveOvertimeApprover : $.saveOvertimeApprover,
                        )}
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
