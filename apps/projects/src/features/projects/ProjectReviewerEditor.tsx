import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { ProjectTimeReportReviewer } from './api';
import { useConfigureProjectReviewer } from './useProjectReviewer';

export function ProjectReviewerEditor({
  organizationSlug,
  projectId,
  expected,
  options,
  onClose,
}: {
  organizationSlug: string;
  projectId: string;
  expected: ProjectTimeReportReviewer;
  options: { value: string; label: string }[];
  onClose: () => void;
}) {
  const { t } = useTranslation('projects');
  const save = useConfigureProjectReviewer(organizationSlug, projectId);
  const form = useForm({
    defaultValues: {
      personId: expected.personId ?? '',
      substitutePersonId: expected.substitutePersonId ?? '',
      reapprovePrimary: false,
      reapproveSubstitute: false,
    },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync({
          personId: value.personId || null,
          expectedPersonId: expected.personId,
          substitutePersonId: value.substitutePersonId || null,
          expectedSubstitutePersonId: expected.substitutePersonId ?? null,
          confirmPrimaryReadmissionId:
            value.reapprovePrimary && value.personId === expected.personId
              ? expected.primaryReadmissionToApprove
              : null,
          confirmSubstituteReadmissionId:
            value.reapproveSubstitute && value.substitutePersonId === expected.substitutePersonId
              ? expected.substituteReadmissionToApprove
              : null,
        });
        form.reset();
        onClose();
      } catch {
        // Preserve the selections with the mutation error.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const primary = useSelector(form.store, (state) => state.values.personId);
  const substitute = useSelector(form.store, (state) => state.values.substitutePersonId);
  useUnsavedChanges(dirty || save.isPending);

  return (
    <RecordPanel
      title={t(($) => $.changeTimeReportReviewers)}
      description={t(($) => $.reviewerDecisionHelp)}
      onClose={onClose}
      busy={save.isPending}
    >
      <form
        className="space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <form.Field name="personId">
          {(field) => (
            <FieldSelect
              label={t(($) => $.primaryReviewer)}
              value={field.state.value}
              onChange={(value) => {
                field.handleChange(value);
                if (!value) form.setFieldValue('substitutePersonId', '');
              }}
              options={[
                { value: '', label: t(($) => $.noPrimaryReviewer) },
                ...options.filter((option) => option.value !== substitute),
              ]}
              disabled={save.isPending}
            />
          )}
        </form.Field>
        {expected.primaryReadmissionToApprove && primary === expected.personId && (
          <form.Field name="reapprovePrimary">
            {(field) => (
              <label className="flex items-center gap-2 text-sm">
                <Checkbox
                  checked={field.state.value}
                  onCheckedChange={(checked) => field.handleChange(checked)}
                  disabled={save.isPending}
                />
                {t(($) => $.reapprovePrimaryReviewer)}
              </label>
            )}
          </form.Field>
        )}
        <form.Field name="substitutePersonId">
          {(field) => (
            <FieldSelect
              label={t(($) => $.substituteReviewer)}
              value={field.state.value}
              onChange={field.handleChange}
              options={[
                { value: '', label: t(($) => $.noSubstituteReviewer) },
                ...options.filter((option) => option.value !== primary),
              ]}
              disabled={save.isPending || !primary}
            />
          )}
        </form.Field>
        {expected.substituteReadmissionToApprove && substitute === expected.substitutePersonId && (
          <form.Field name="reapproveSubstitute">
            {(field) => (
              <label className="flex items-center gap-2 text-sm">
                <Checkbox
                  checked={field.state.value}
                  onCheckedChange={(checked) => field.handleChange(checked)}
                  disabled={save.isPending}
                />
                {t(($) => $.reapproveSubstituteReviewer)}
              </label>
            )}
          </form.Field>
        )}
        <ErrorMessage error={save.error} />
        <Button type="submit" disabled={!dirty || save.isPending}>
          {t(($) => $.saveTimeReportReviewers)}
        </Button>
      </form>
    </RecordPanel>
  );
}
