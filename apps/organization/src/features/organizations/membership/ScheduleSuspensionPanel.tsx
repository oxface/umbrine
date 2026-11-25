import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { Membership } from '../api';
import type { useOrganization } from '../details/useOrganization';

export function ScheduleSuspensionPanel({
  member,
  timeZoneId,
  save,
  onClose,
}: {
  member: Membership;
  timeZoneId: string;
  save: ReturnType<typeof useOrganization>['scheduleSuspension'];
  onClose: () => void;
}) {
  const { t } = useTranslation('organization');
  const form = useForm({
    defaultValues: { date: '', time: '' },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync({
          userId: member.userId,
          body: {
            expectedVersion: member.version,
            date: value.date,
            time: `${value.time}:00`,
            timeZoneId,
          },
        });
        onClose();
      } catch {
        // Keep the selected cutoff available when saving fails.
      }
    },
  });
  const { date, time } = useSelector(form.store, (state) => state.values);
  const ready = Boolean(date && time && !save.isPending);
  useUnsavedChanges(Boolean(date || time || save.isPending));

  return (
    <RecordPanel
      title={t(($) => $['organizationMembers.scheduleSuspension'])}
      description={t(($) => $['organizationMembers.scheduleSuspensionHelp'], {
        name: member.displayName,
        zone: timeZoneId,
      })}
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
        <div className="grid gap-3 sm:grid-cols-2">
          <TextField
            label={t(($) => $['organizationMembers.cutoffDate'])}
            type="date"
            value={date}
            onChange={(value) => form.setFieldValue('date', value)}
            disabled={save.isPending}
          />
          <TextField
            label={t(($) => $['organizationMembers.cutoffTime'])}
            type="time"
            value={time}
            onChange={(value) => form.setFieldValue('time', value)}
            disabled={save.isPending}
          />
        </div>
        <ErrorMessage error={save.error} />
        <Button type="submit" className="w-fit" disabled={!ready}>
          {t(($) => $['organizationMembers.scheduleSuspension'])}
        </Button>
      </form>
    </RecordPanel>
  );
}
