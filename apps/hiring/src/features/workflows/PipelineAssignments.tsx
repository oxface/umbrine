import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { interviewsApi } from '../interviews/api';
import { activityKeyFor, workflowsApi, type Pipeline } from './api';

export function PipelineAssignments({
  organizationSlug,
  pipeline,
  onClose,
  onSaved,
}: {
  organizationSlug: string;
  pipeline: Pipeline;
  onClose: () => void;
  onSaved: (pipeline: Pipeline) => void;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const stagePosition = Number(pipeline.stagePosition);
  const stage = pipeline.template.stages[stagePosition];
  const members = useQuery({
    queryKey: ['hiring-workflow-members', account.user.id, organizationSlug],
    queryFn: () => workflowsApi.members(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const sessions = useQuery({
    queryKey: [
      'hiring-workflow-sessions',
      account.user.id,
      organizationSlug,
      pipeline.considerationSlug,
    ],
    queryFn: () =>
      interviewsApi.list(
        organizationSlug,
        { pageIndex: 0, pageSize: 100 },
        pipeline.considerationSlug,
      ),
    meta: { errorDisplay: 'inline' },
  });
  const save = useMutation({
    mutationFn: (values: {
      reason: string;
      approverIds: string[];
      assessments: Pipeline['assessments'];
    }) =>
      workflowsApi.assign(organizationSlug, pipeline.considerationSlug, {
        ...values,
        assessments: values.assessments.filter(
          (item) => item.sessionSlug && item.assessorIds.length,
        ),
        expectedVersion: pipeline.version,
      }),
    meta: { errorDisplay: 'inline' },
    onSuccess: onSaved,
  });
  const form = useForm({
    defaultValues: {
      reason: '',
      approverIds: stage.approverRoles.map((_, index) => pipeline.assignedApprovers[index] ?? ''),
      assessments: stage.interviews.map(
        (_, position) =>
          pipeline.assessments.find((item) => Number(item.interviewPosition) === position) ?? {
            interviewPosition: position,
            sessionSlug: '',
            assessorIds: [],
          },
      ),
    },
    onSubmit: ({ value }) => {
      save.mutate(value);
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => state.isDirty);
  useUnsavedChanges(dirty || save.isPending);
  const choose = { value: '', label: t(($) => $['workflow.choose']) };
  const people = members.data ?? [];
  return (
    <RecordPanel title={t(($) => $['workflow.assign'])} onClose={onClose} busy={save.isPending}>
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        {stage.approverRoles.map((role, index) => (
          <FieldSelect
            key={role}
            label={role}
            value={values.approverIds[index]}
            options={[
              choose,
              ...people.map((member) => ({ value: member.id, label: member.name })),
            ]}
            loading={members.isPending}
            disabled={save.isPending}
            onChange={(id) =>
              form.setFieldValue('approverIds', (ids) =>
                ids.map((current, position) => (position === index ? id : current)),
              )
            }
          />
        ))}
        {people
          .filter((member) => !member.canApprove && values.approverIds.includes(member.id))
          .map((member) => (
            <p key={member.id} role="status" className="m-0 text-sm text-muted-foreground">
              {t(($) => $['workflow.approverAccessWarning'], { name: member.name })}
            </p>
          ))}
        {stage.interviews.map((activity, position) => {
          const assignment = values.assessments[position];
          const key = activityKeyFor(stagePosition, position);
          const matching =
            sessions.data?.items.filter((session) => Number(session.activityKey) === key) ?? [];
          const update = (change: Partial<Pipeline['assessments'][number]>) =>
            form.setFieldValue('assessments', (items) =>
              items.map((item, index) => (index === position ? { ...item, ...change } : item)),
            );
          return (
            <fieldset key={position} className="grid gap-3 rounded-lg border p-4">
              <legend className="px-2 text-sm font-medium">{activity.name}</legend>
              <FieldSelect
                label={t(($) => $['workflow.session'])}
                value={assignment.sessionSlug}
                options={[
                  choose,
                  ...matching.map((session) => ({
                    value: session.slug,
                    label: `${session.name} · ${new Date(session.startedAt).toLocaleString()}`,
                  })),
                ]}
                loading={sessions.isFetching}
                disabled={save.isPending}
                onChange={(sessionSlug) => update({ sessionSlug })}
              />
              {assignment.sessionSlug && (
                <div className="grid gap-2">
                  <p className="m-0 text-sm font-medium">
                    {t(($) => $['workflow.requiredAssessors'])} ·{' '}
                    {t(($) => $['workflow.minimumCount'], {
                      count: Number(activity.requiredAssessorCount),
                    })}
                  </p>
                  {people.map((member) => (
                    <label key={member.id} className="flex items-center gap-2 text-sm">
                      <Checkbox
                        checked={assignment.assessorIds.includes(member.id)}
                        disabled={save.isPending}
                        onCheckedChange={(checked) =>
                          update({
                            assessorIds: checked
                              ? [...assignment.assessorIds, member.id]
                              : assignment.assessorIds.filter((id) => id !== member.id),
                          })
                        }
                      />
                      {member.name}
                    </label>
                  ))}
                </div>
              )}
            </fieldset>
          );
        })}
        <form.Field name="reason">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['workflow.reason'])}
              maxLength={4000}
              disabled={save.isPending}
            />
          )}
        </form.Field>
        <ErrorMessage error={save.error ?? members.error ?? sessions.error} />
        <Button
          type="submit"
          disabled={
            values.approverIds.some((id) => !id) ||
            new Set(values.approverIds).size !== values.approverIds.length ||
            values.assessments.some(
              (item, position) =>
                item.sessionSlug &&
                item.assessorIds.length < Number(stage.interviews[position].requiredAssessorCount),
            ) ||
            save.isPending
          }
        >
          {t(($) => $['workflow.saveAssignments'])}
        </Button>
      </form>
    </RecordPanel>
  );
}
