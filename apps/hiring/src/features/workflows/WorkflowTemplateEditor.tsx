import { PlusIcon, Trash2Icon } from 'lucide-react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { blueprintApi, type BlueprintContent } from '../openings/blueprint/api';
import { OpeningBlueprintSections } from '../openings/blueprint/OpeningBlueprintSections';
import { RequiredAssessorCountField } from './RequiredAssessorCountField';
import { workflowsApi, type WorkflowStage, type WorkflowTemplate } from './api';

function interview(name: string, responsibilities: string[], requiredAssessorCount = 1) {
  const sections = responsibilities.map((responsibility, position) => ({
    key: `section-${position + 1}`,
    title: responsibility,
    responsibility,
    objective: '',
    minutes: 25,
    criterionSlugs: [],
  }));
  return {
    name,
    requiresLibraryQuestion: false,
    requiredAssessorCount,
    blueprint: { name, description: '', totalMinutes: sections.length * 25, sections },
  };
}

function companyStages(): WorkflowStage[] {
  return [
    { name: 'Application review', kind: 'ApplicationReview', approverRoles: [], interviews: [] },
    {
      name: 'Recruiter screening',
      kind: 'Assessment',
      approverRoles: ['Screening approver'],
      interviews: [interview('Recruiter screening', ['Recruiter'])],
    },
    {
      name: 'Technical and PM',
      kind: 'Assessment',
      approverRoles: ['Assessment approver'],
      interviews: [interview('Technical and PM', ['Developer', 'PM'], 2)],
    },
    {
      name: 'Management interview',
      kind: 'Assessment',
      approverRoles: ['Hiring approver'],
      interviews: [interview('Management interview', ['Hiring manager'])],
    },
    { name: 'Offer', kind: 'Offer', approverRoles: [], interviews: [] },
  ];
}

export function WorkflowTemplateEditor({
  organizationSlug,
  openingSlug,
  initial,
  onClose,
  onPublished,
  canPublishAndUse,
}: {
  organizationSlug: string;
  openingSlug: string;
  initial?: WorkflowTemplate;
  onClose: () => void;
  onPublished: (item: WorkflowTemplate, useOnOpening: boolean) => void;
  canPublishAndUse: boolean;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const blueprint = useQuery({
    queryKey: ['opening-blueprint', account.user.id, organizationSlug, openingSlug],
    queryFn: () => blueprintApi.get(organizationSlug, openingSlug),
    meta: { errorDisplay: 'inline' },
  });
  const publish = useMutation({
    mutationFn: ({
      useOnOpening: _useOnOpening,
      ...body
    }: {
      name: string;
      stages: WorkflowStage[];
      useOnOpening: boolean;
    }) =>
      workflowsApi.publish(organizationSlug, {
        ...body,
        templateId: initial?.id ?? null,
        expectedRevision: initial?.revision ?? 0,
      }),
    onSuccess: (item, value) => onPublished(item, value.useOnOpening),
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: {
      name: initial?.name ?? 'Engineering hiring',
      stages: initial?.stages ?? companyStages(),
      useOnOpening: false,
    },
    onSubmit: ({ value }) => {
      publish.mutate(value);
    },
  });
  const { name, stages } = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => state.isDirty);
  useUnsavedChanges(dirty || publish.isPending);
  const setStages = (next: WorkflowStage[]) => form.setFieldValue('stages', next);
  const changeStage = (position: number, next: WorkflowStage) =>
    setStages(stages.map((stage, index) => (index === position ? next : stage)));
  const moveStage = (position: number, offset: number) => {
    const next = [...stages];
    [next[position], next[position + offset]] = [next[position + offset], next[position]];
    setStages(next);
  };
  const changeBlueprint = (position: number, activity: number, value: BlueprintContent) => {
    const stage = stages[position];
    changeStage(position, {
      ...stage,
      interviews: stage.interviews.map((item, index) =>
        index === activity ? { ...item, blueprint: value } : item,
      ),
    });
  };
  return (
    <RecordPanel
      title={t(($) => $[initial ? 'workflow.newRevision' : 'workflow.newTemplate'])}
      onClose={onClose}
      busy={publish.isPending}
    >
      <form
        className="grid gap-5"
        onSubmit={(event) => {
          event.preventDefault();
          form.setFieldValue(
            'useOnOpening',
            (event.nativeEvent as SubmitEvent).submitter?.getAttribute('value') === 'use',
          );
          void form.handleSubmit();
        }}
      >
        <form.Field name="name">
          {(field) => (
            <FormTextField
              field={field}
              label={t(($) => $['workflow.templateName'])}
              maxLength={200}
              disabled={publish.isPending}
            />
          )}
        </form.Field>
        {stages.map((stage, position) => (
          <fieldset key={position} className="grid gap-3 rounded-lg border p-4">
            <legend className="px-2 text-sm font-medium">{stage.name}</legend>
            <TextField
              label={t(($) => $['workflow.stageName'])}
              value={stage.name}
              disabled={publish.isPending}
              onChange={(value) => changeStage(position, { ...stage, name: value })}
            />
            {stage.kind === 'Assessment' && (
              <fieldset className="grid gap-3">
                <legend className="text-sm font-medium">
                  {t(($) => $['workflow.approverRoles'])}
                </legend>
                <p className="m-0 text-sm text-muted-foreground">
                  {t(($) => $['workflow.approverRolesHelp'])}
                </p>
                {stage.approverRoles.map((role, roleIndex) => (
                  <div key={roleIndex} className="flex items-end gap-2">
                    <div className="min-w-0 flex-1">
                      <TextField
                        label={t(($) => $['workflow.approverRole'], { number: roleIndex + 1 })}
                        value={role}
                        maxLength={200}
                        disabled={publish.isPending}
                        onChange={(value) =>
                          changeStage(position, {
                            ...stage,
                            approverRoles: stage.approverRoles.map((name, index) =>
                              index === roleIndex ? value : name,
                            ),
                          })
                        }
                      />
                    </div>
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon"
                      disabled={publish.isPending}
                      aria-label={t(($) => $['workflow.removeApproverRole'], {
                        number: roleIndex + 1,
                      })}
                      onClick={() =>
                        changeStage(position, {
                          ...stage,
                          approverRoles: stage.approverRoles.filter(
                            (_, index) => index !== roleIndex,
                          ),
                        })
                      }
                    >
                      <Trash2Icon aria-hidden="true" />
                    </Button>
                  </div>
                ))}
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  className="justify-self-start"
                  disabled={publish.isPending || stage.approverRoles.length >= 10}
                  onClick={() =>
                    changeStage(position, {
                      ...stage,
                      approverRoles: [...stage.approverRoles, ''],
                    })
                  }
                >
                  <PlusIcon aria-hidden="true" />
                  {t(($) => $['workflow.addApproverRole'])}
                </Button>
              </fieldset>
            )}
            {stage.interviews.map((activity, index) => (
              <div key={index} className="grid gap-2 border-t pt-3">
                <TextField
                  label={t(($) => $['workflow.interviewName'])}
                  value={activity.name}
                  disabled={publish.isPending}
                  onChange={(value) =>
                    changeStage(position, {
                      ...stage,
                      interviews: stage.interviews.map((item, itemIndex) =>
                        itemIndex === index
                          ? { ...item, name: value, blueprint: { ...item.blueprint, name: value } }
                          : item,
                      ),
                    })
                  }
                />
                <RequiredAssessorCountField
                  value={Number(activity.requiredAssessorCount)}
                  disabled={publish.isPending}
                  onChange={(requiredAssessorCount) =>
                    changeStage(position, {
                      ...stage,
                      interviews: stage.interviews.map((item, itemIndex) =>
                        itemIndex === index ? { ...item, requiredAssessorCount } : item,
                      ),
                    })
                  }
                />
                <label className="flex items-center gap-3 text-sm">
                  <Checkbox
                    checked={activity.requiresLibraryQuestion ?? false}
                    disabled={publish.isPending}
                    onCheckedChange={(requiresLibraryQuestion) =>
                      changeStage(position, {
                        ...stage,
                        interviews: stage.interviews.map((item, itemIndex) =>
                          itemIndex === index ? { ...item, requiresLibraryQuestion } : item,
                        ),
                      })
                    }
                  />
                  {t(($) => $['workflow.requireLibraryQuestion'])}
                </label>
                <p className="m-0 text-sm text-muted-foreground">
                  {activity.blueprint.sections.map((section) => section.title).join(' · ')}
                </p>
                {blueprint.data && (
                  <details>
                    <summary className="cursor-pointer text-sm">
                      {t(($) => $['blueprint.sections'])}
                    </summary>
                    <OpeningBlueprintSections
                      editor={{
                        content: activity.blueprint,
                        record: blueprint.data,
                        editable: !publish.isPending,
                        update: (content) => changeBlueprint(position, index, content),
                      }}
                    />
                  </details>
                )}
                <div className="flex flex-wrap gap-2">
                  {blueprint.data && Number(blueprint.data.version) > 0 && (
                    <Button
                      type="button"
                      variant="outline"
                      disabled={publish.isPending}
                      onClick={() => {
                        if (blueprint.data)
                          changeBlueprint(position, index, blueprint.data.content);
                      }}
                    >
                      {t(($) => $['workflow.useBlueprint'])}
                    </Button>
                  )}
                  {stage.interviews.length > 1 && (
                    <Button
                      type="button"
                      variant="outline"
                      disabled={publish.isPending}
                      onClick={() =>
                        changeStage(position, {
                          ...stage,
                          interviews: stage.interviews.filter(
                            (_, itemIndex) => itemIndex !== index,
                          ),
                        })
                      }
                    >
                      {t(($) => $['workflow.removeInterview'])}
                    </Button>
                  )}
                </div>
              </div>
            ))}
            {stage.kind === 'Assessment' && (
              <div className="flex flex-wrap gap-2">
                <Button
                  type="button"
                  variant="outline"
                  disabled={publish.isPending}
                  onClick={() =>
                    changeStage(position, {
                      ...stage,
                      interviews: [
                        ...stage.interviews,
                        interview('Additional interview', ['Interviewer']),
                      ],
                    })
                  }
                >
                  {t(($) => $['workflow.addInterview'])}
                </Button>
                {position > 1 && (
                  <Button
                    type="button"
                    variant="outline"
                    disabled={publish.isPending}
                    onClick={() => moveStage(position, -1)}
                  >
                    {t(($) => $['workflow.moveEarlier'])}
                  </Button>
                )}
                {position < stages.length - 2 && (
                  <Button
                    type="button"
                    variant="outline"
                    disabled={publish.isPending}
                    onClick={() => moveStage(position, 1)}
                  >
                    {t(($) => $['workflow.moveLater'])}
                  </Button>
                )}
                {stages.length > 3 && (
                  <Button
                    type="button"
                    variant="outline"
                    disabled={publish.isPending}
                    onClick={() => setStages(stages.filter((_, index) => index !== position))}
                  >
                    {t(($) => $['workflow.removeStage'])}
                  </Button>
                )}
              </div>
            )}
          </fieldset>
        ))}
        <Button
          type="button"
          variant="outline"
          disabled={publish.isPending}
          className="justify-self-start"
          onClick={() =>
            setStages([
              ...stages.slice(0, -1),
              {
                name: 'Additional assessment',
                kind: 'Assessment',
                approverRoles: [],
                interviews: [interview('Additional assessment', ['Interviewer'])],
              },
              stages[stages.length - 1],
            ])
          }
        >
          {t(($) => $['workflow.addStage'])}
        </Button>
        <ErrorMessage error={publish.error ?? blueprint.error} />
        <div className="flex flex-wrap gap-2">
          {canPublishAndUse && (
            <Button
              type="submit"
              value="use"
              disabled={
                !name.trim() ||
                stages.some(
                  (stage) =>
                    !stage.name.trim() ||
                    stage.interviews.some((item) => !item.name.trim()) ||
                    stage.approverRoles.some((role) => !role.trim()),
                ) ||
                publish.isPending
              }
            >
              {t(($) => $['workflow.publishAndUse'])}
            </Button>
          )}
          <Button
            type="submit"
            variant={canPublishAndUse ? 'outline' : 'default'}
            disabled={
              !name.trim() ||
              stages.some(
                (stage) =>
                  !stage.name.trim() ||
                  stage.interviews.some((item) => !item.name.trim()) ||
                  stage.approverRoles.some((role) => !role.trim()),
              ) ||
              publish.isPending
            }
          >
            {t(($) => $['workflow.publishTemplate'])}
          </Button>
        </div>
      </form>
    </RecordPanel>
  );
}
