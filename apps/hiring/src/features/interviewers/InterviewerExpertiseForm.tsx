import { SaveIcon, RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { CriterionRevisionPicker } from '../../shared/criteria/CriterionRevisionPicker';
import { InterviewerQualificationEditor } from './InterviewerQualificationEditor';
import { useInterviewerExpertiseEditor } from './useInterviewerExpertiseEditor';
import type { InterviewerExpertise } from './api';
export function InterviewerExpertiseForm({
  organizationSlug,
  profile,
  editable,
  onSaved,
}: {
  organizationSlug: string;
  profile: InterviewerExpertise;
  editable: boolean;
  onSaved: () => void;
}) {
  const { t } = useTranslation('hiring');
  const { t: common } = useTranslation('common');
  const editor = useInterviewerExpertiseEditor(organizationSlug, profile, onSaved);
  const disabled = !editable || editor.pending;
  return (
    <div className="grid min-w-0 gap-6">
      <ErrorMessage error={editor.error} />
      <label className="flex min-h-11 items-center gap-3 text-sm">
        <Checkbox
          checked={editor.values.isAcceptingInterviews}
          disabled={disabled}
          onCheckedChange={(value) => editor.form.setFieldValue('isAcceptingInterviews', value)}
        />
        {t(($) => $['registry.accepting'])}
      </label>
      <editor.form.Field name="technologies">
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['expertise.technologies'])}
            description={t(($) => $['expertise.technologiesHelp'])}
            rows={3}
            disabled={disabled}
          />
        )}
      </editor.form.Field>
      <section className="grid min-w-0 gap-4" aria-label={t(($) => $['expertise.criteria'])}>
        <h3 className="m-0 text-sm font-semibold">{t(($) => $['expertise.criteria'])}</h3>
        {!editor.values.qualifications.length && (
          <p className="m-0 text-sm text-muted-foreground">{t(($) => $['expertise.none'])}</p>
        )}
        {editor.values.qualifications.map((qualification) => (
          <InterviewerQualificationEditor
            key={qualification.criterionSlug}
            organizationSlug={organizationSlug}
            qualification={qualification}
            disabled={disabled}
            onChange={editor.updateQualification}
            onRemove={() => editor.removeCriterion(qualification.criterionSlug)}
          />
        ))}
        {editable && (
          <CriterionRevisionPicker
            organizationSlug={organizationSlug}
            selected={editor.values.qualifications}
            onAdd={editor.addCriterion}
            disabled={disabled}
          />
        )}
      </section>
      <editor.form.Field name="notes">
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['expertise.notes'])}
            rows={4}
            maxLength={8000}
            disabled={disabled}
          />
        )}
      </editor.form.Field>
      {editable && (
        <div className="flex flex-wrap items-center gap-3">
          <Button
            disabled={editor.pending || !editor.dirty || editor.invalid}
            onClick={() => editor.save.mutate()}
          >
            <SaveIcon aria-hidden="true" />
            {t(($) => $['expertise.save'])}
          </Button>
          <Button
            variant="outline"
            disabled={editor.pending}
            onClick={() => void editor.reloadSaved()}
          >
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['expertise.reload'])}
          </Button>
          <SaveStatus
            state={
              editor.error
                ? 'error'
                : editor.pending
                  ? 'saving'
                  : editor.dirty
                    ? 'unsaved'
                    : 'saved'
            }
            label={common(
              ($) =>
                $[
                  editor.error
                    ? 'feedback.requestFailed'
                    : editor.pending
                      ? 'activity.saving'
                      : editor.dirty
                        ? 'activity.unsaved'
                        : 'activity.saved'
                ],
            )}
          />
        </div>
      )}
    </div>
  );
}
