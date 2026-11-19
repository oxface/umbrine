import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { SaveIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { probationApi, type CaseDetail, type CaseSetup } from './api';
import { ProbationPlanFields } from './ProbationPlanFields';
import { useProbationMembers } from './useProbationQueries';
import { useCaseMutation } from './useCaseMutation';

export function ProbationSetupPanel({
  organizationSlug,
  detail,
  setup,
  available,
  onClose,
}: {
  organizationSlug: string;
  detail: CaseDetail;
  setup: CaseSetup;
  available: boolean;
  onClose: () => void;
}) {
  const { t } = useTranslation('personnel');
  const [observed] = useState(detail);
  const canSubmit = available && detail.version === observed.version;
  const reviewLocked = !observed.hr?.canEditReviewSetup;
  const members = useProbationMembers(organizationSlug, !reviewLocked);
  const save = useCaseMutation(organizationSlug, detail.case.id, (value: CaseSetup) =>
    probationApi.saveSetup(organizationSlug, detail.case.id, {
      setup: value,
      expectedVersion: observed.version,
    }),
  );
  const form = useForm({
    defaultValues: setup,
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value);
        onClose();
      } catch {
        // Retain the form for correction or retry.
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => state.isDirty);
  useUnsavedChanges(dirty || save.isPending);
  const duration =
    (Date.parse(observed.case.endOn) - Date.parse(observed.case.startOn)) / 86_400_000 + 1;
  const choices = [
    { value: '', label: t(($) => $['probation.unassigned']) },
    ...(members.data ?? []).map(({ userId, name }) => ({ value: userId, label: name })),
  ];

  return (
    <RecordPanel title={t(($) => $['probation.editSetup'])} onClose={onClose} busy={save.isPending}>
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (canSubmit) void form.handleSubmit();
        }}
      >
        <fieldset className="space-y-4" disabled={save.isPending}>
          {!reviewLocked && (
            <div className="grid gap-3 sm:grid-cols-2">
              {(
                [
                  ['mentorUserId', 'mentor'],
                  ['consolidatorUserId', 'consolidator'],
                  ['approverUserId', 'approver'],
                ] as const
              ).map(([key, label]) => (
                <FieldSelect
                  key={key}
                  label={t(($) => $[`probation.${label}`])}
                  value={values[key] ?? ''}
                  options={choices}
                  loading={members.isFetching}
                  error={members.error}
                  onRetry={() => void members.refetch()}
                  onChange={(id) => form.setFieldValue(key, id || null)}
                />
              ))}
            </div>
          )}
          <ProbationPlanFields
            organizationSlug={organizationSlug}
            plan={values.plan}
            duration={duration}
            reviewLocked={reviewLocked}
            onChange={(plan) => form.setFieldValue('plan', plan)}
          />
          <TextField
            label={t(($) => $['probation.privateNotes'])}
            description={t(($) => $['probation.privateNotesHelp'])}
            rows={4}
            maxLength={8000}
            value={values.hrNotes}
            onChange={(notes) => form.setFieldValue('hrNotes', notes)}
          />
        </fieldset>
        <ErrorMessage error={save.error} />
        {!canSubmit && (
          <p role="status" className="text-sm text-muted-foreground">
            {t(($) => $['probation.caseChanged'])}
          </p>
        )}
        <Button
          type="submit"
          disabled={!canSubmit || !dirty || save.isPending || !values.plan.expectations.trim()}
        >
          <SaveIcon aria-hidden="true" />
          {t(($) => $['probation.save'])}
        </Button>
      </form>
    </RecordPanel>
  );
}
