import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { probationApi, type CaseDetail, type Outcome } from './api';
import { useCaseMutation } from './useCaseMutation';

export type CaseAction = 'contribute' | 'extension' | 'cancel' | 'decide';

const outcomes = ['Successful', 'Unsuccessful'] as const;

export function ProbationActionPanel({
  organizationSlug,
  detail,
  action,
  available,
  onClose,
}: {
  organizationSlug: string;
  detail: CaseDetail;
  action: CaseAction;
  available: boolean;
  onClose: () => void;
}) {
  const { t } = useTranslation('personnel');
  const [observed] = useState(detail);
  const canSubmit = available && detail.version === observed.version;
  const caseId = observed.case.id;
  const expectedVersion = observed.version;
  const save = useCaseMutation(
    organizationSlug,
    caseId,
    (values: { note: string; evidence: string; date: string; outcome: Outcome }) => {
      switch (action) {
        case 'contribute':
          return probationApi.contribute(organizationSlug, caseId, {
            comment: values.note,
            evidenceUrl: values.evidence || null,
            expectedVersion,
          });
        case 'extension':
          return probationApi.extend(organizationSlug, caseId, {
            reason: values.note,
            endOn: values.date,
            expectedVersion,
          });
        case 'cancel':
          return probationApi.cancel(organizationSlug, caseId, {
            reason: values.note,
            expectedVersion,
          });
        case 'decide':
          if (!values.outcome) throw new Error(t(($) => $['probation.chooseOutcome']));
          return probationApi.decide(organizationSlug, caseId, {
            outcome: values.outcome,
            note: values.note,
            expectedVersion,
          });
      }
    },
  );
  const form = useForm({
    defaultValues: { note: '', evidence: '', date: '', outcome: null as Outcome },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value);
        onClose();
      } catch {
        // Leave the form open so the user can correct or copy their input.
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => state.isDirty);
  useUnsavedChanges(dirty || save.isPending);

  const title = t(($) => $[`probation.${action}`]);
  const noteLabel =
    action === 'contribute' ? 'comment' : action === 'decide' ? 'outcomeNote' : 'reason';
  const valid =
    Boolean(values.note.trim() || (action === 'contribute' && values.evidence.trim())) &&
    (action !== 'extension' || values.date > observed.case.endOn) &&
    (action !== 'decide' || !!values.outcome);

  return (
    <RecordPanel title={title} onClose={onClose} busy={save.isPending}>
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (canSubmit) void form.handleSubmit();
        }}
      >
        <fieldset className="space-y-4" disabled={save.isPending}>
          {action === 'extension' && (
            <TextField
              label={t(($) => $['probation.newEnd'])}
              type="date"
              min={observed.case.endOn}
              value={values.date}
              onChange={(value) => form.setFieldValue('date', value)}
            />
          )}
          {action === 'decide' && (
            <FieldSelect
              label={t(($) => $['probation.outcome'])}
              value={values.outcome ?? ''}
              options={[
                { value: '', label: t(($) => $['probation.chooseOutcome']) },
                ...outcomes.map((outcome) => ({
                  value: outcome,
                  label: t(($) => $[`probation.${outcome}`]),
                })),
              ]}
              onChange={(value) => form.setFieldValue('outcome', value ? (value as Outcome) : null)}
            />
          )}
          <TextField
            label={t(($) => $[`probation.${noteLabel}`])}
            rows={4}
            maxLength={action === 'contribute' ? 8000 : 2000}
            value={values.note}
            onChange={(value) => form.setFieldValue('note', value)}
          />
          {action === 'contribute' && (
            <TextField
              label={t(($) => $['probation.evidence'])}
              maxLength={2048}
              value={values.evidence}
              onChange={(value) => form.setFieldValue('evidence', value)}
            />
          )}
        </fieldset>
        <ErrorMessage error={save.error} />
        {!canSubmit && (
          <p role="status" className="text-sm text-muted-foreground">
            {t(($) => $['probation.caseChanged'])}
          </p>
        )}
        <Button
          type="submit"
          variant={action === 'cancel' ? 'destructive' : 'default'}
          disabled={!canSubmit || !valid || save.isPending}
        >
          {action === 'contribute' ? t(($) => $['probation.post']) : title}
        </Button>
      </form>
    </RecordPanel>
  );
}
