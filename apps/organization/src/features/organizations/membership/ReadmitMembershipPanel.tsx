import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { Membership } from '../api';
import type { useOrganization } from '../details/useOrganization';

export function ReadmitMembershipPanel({
  member,
  save,
  onClose,
}: {
  member: Membership;
  save: ReturnType<typeof useOrganization>['readmit'];
  onClose: () => void;
}) {
  const { t } = useTranslation('organization');
  const form = useForm({
    defaultValues: { reason: '' },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync({
          userId: member.userId,
          body: { expectedVersion: member.version, reason: value.reason.trim() },
        });
        onClose();
      } catch {
        // Retain the reason alongside the operation error.
      }
    },
  });
  const reason = useSelector(form.store, (state) => state.values.reason);
  const ready = reason.trim().length > 0 && reason.length <= 500 && !save.isPending;
  useUnsavedChanges(Boolean(reason || save.isPending));

  return (
    <RecordPanel
      title={t(($) => $['organizationMembers.readmit'])}
      description={t(($) => $['organizationMembers.readmissionHelp'], { name: member.displayName })}
      busy={save.isPending}
      onClose={onClose}
    >
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (ready) void form.handleSubmit();
        }}
      >
        <TextField
          label={t(($) => $['organizationMembers.readmissionReason'])}
          rows={3}
          maxLength={500}
          value={reason}
          onChange={(value) => form.setFieldValue('reason', value)}
          disabled={save.isPending}
        />
        <ErrorMessage error={save.error} />
        <Button type="submit" className="w-fit" disabled={!ready}>
          {t(($) => $['organizationMembers.readmit'])}
        </Button>
      </form>
    </RecordPanel>
  );
}
