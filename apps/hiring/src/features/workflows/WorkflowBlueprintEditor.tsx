import type { components } from '@umbrine/api-client/schema';
import { useHiringPermissions } from '../../shared/access/useHiringPermissions';
import { OpeningInterviewKit } from './OpeningInterviewKit';
import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { MinutesField } from '@umbrine/ui/components/minutes-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { blueprintApi, type Blueprint, type BlueprintContent } from '../openings/blueprint/api';
import { OpeningBlueprintSections } from '../openings/blueprint/OpeningBlueprintSections';
import { RequiredAssessorCountField } from './RequiredAssessorCountField';
import { workflowsApi, type OpeningWorkflow } from './api';

type Props = {
  organizationSlug: string;
  openingSlug: string;
  plan: OpeningWorkflow;
  position: { stage: number; interview: number };
  onSaved: (plan: OpeningWorkflow) => void;
  onClose: () => void;
};

export function WorkflowBlueprintEditor(props: Props) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const { organizationSlug, openingSlug } = props;
  const query = useQuery({
    queryKey: ['opening-blueprint', account.user.id, organizationSlug, openingSlug],
    queryFn: () => blueprintApi.get(organizationSlug, openingSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <RecordPanel title={t(($) => $['workflow.editBlueprint'])} onClose={props.onClose}>
      <QueryContent state={query} loading={t(($) => $['workflow.loading'])}>
        {(record) => <BlueprintForm {...props} record={record} />}
      </QueryContent>
    </RecordPanel>
  );
}

function BlueprintForm({
  organizationSlug,
  openingSlug,
  plan,
  position,
  onSaved,
  record,
}: Props & { record: Blueprint }) {
  const { t } = useTranslation('hiring');
  const permissions = useHiringPermissions(organizationSlug);
  const [sourceSnapshot] = useState(record);
  const activity = plan.template.stages[position.stage].interviews[position.interview];
  const save = useMutation({
    mutationFn: ({
      blueprint,
      requiresLibraryQuestion,
      requiredAssessorCount,
      kitQuestions,
    }: {
      blueprint: BlueprintContent;
      requiresLibraryQuestion: boolean;
      requiredAssessorCount: number;
      kitQuestions: components['schemas']['HiringKitQuestion'][];
    }) =>
      workflowsApi.saveBlueprint(organizationSlug, openingSlug, {
        blueprint,
        requiresLibraryQuestion,
        requiredAssessorCount,
        kitQuestions: permissions.canViewContent
          ? kitQuestions.filter((question) =>
              blueprint.sections.some((section) => section.key === question.sectionKey),
            )
          : undefined,
        expectedVersion: plan.version,
        expectedOpeningSourceVersion: sourceSnapshot.opening.sourceVersion,
        stagePosition: position.stage,
        interviewPosition: position.interview,
      }),
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: {
      blueprint: activity.blueprint,
      requiresLibraryQuestion: activity.requiresLibraryQuestion,
      kitQuestions: activity.kitQuestions ?? [],
      requiredAssessorCount: Number(activity.requiredAssessorCount),
    },
    onSubmit: ({ value }) => {
      save.mutate(value);
    },
  });
  const { blueprint, requiresLibraryQuestion, requiredAssessorCount, kitQuestions } = useSelector(
    form.store,
    (state) => state.values,
  );
  const dirty = useSelector(form.store, (state) => state.isDirty);
  useUnsavedChanges(dirty || save.isPending);
  const update = (value: BlueprintContent) => form.setFieldValue('blueprint', value);
  return (
    <form
      className="grid gap-5"
      onSubmit={(event) => {
        event.preventDefault();
        void form.handleSubmit();
      }}
    >
      <form.Field name="blueprint.name">
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['blueprint.name'])}
            maxLength={200}
            disabled={save.isPending}
          />
        )}
      </form.Field>
      <MinutesField
        label={t(($) => $['blueprint.totalBudget'])}
        value={blueprint.totalMinutes}
        disabled={save.isPending}
        onChange={(totalMinutes) => update({ ...blueprint, totalMinutes })}
      />
      <RequiredAssessorCountField
        value={requiredAssessorCount}
        onChange={(count) => form.setFieldValue('requiredAssessorCount', count)}
        disabled={save.isPending}
      />
      <label className="flex items-center gap-3 text-sm">
        <Checkbox
          checked={requiresLibraryQuestion}
          disabled={save.isPending}
          onCheckedChange={(value) => form.setFieldValue('requiresLibraryQuestion', value)}
        />
        {t(($) => $['workflow.requireLibraryQuestion'])}
      </label>
      <OpeningBlueprintSections
        editor={{
          content: blueprint,
          record: sourceSnapshot,
          editable: !save.isPending,
          update,
        }}
      />
      {permissions.canViewContent && (
        <OpeningInterviewKit
          organizationSlug={organizationSlug}
          sections={blueprint.sections}
          criteria={sourceSnapshot.opening.source.criteria}
          value={kitQuestions}
          onChange={(questions) => form.setFieldValue('kitQuestions', questions)}
          disabled={save.isPending}
        />
      )}
      <ErrorMessage error={save.error} />
      <Button type="submit" disabled={!dirty || save.isPending}>
        {t(($) => $['workflow.saveBlueprint'])}
      </Button>
    </form>
  );
}
