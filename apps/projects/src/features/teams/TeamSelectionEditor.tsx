import { useForm, useSelector } from '@tanstack/react-form';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export function TeamSelectionEditor({
  title,
  label,
  saveLabel,
  options,
  busy,
  error,
  onSave,
  onClose,
}: {
  title: string;
  label: string;
  saveLabel: string;
  options: { value: string; label: string }[];
  busy: boolean;
  error: Error | null;
  onSave: (id: string) => Promise<unknown>;
  onClose: () => void;
}) {
  const form = useForm({
    defaultValues: { selection: '' },
    onSubmit: async ({ value }) => {
      try {
        await onSave(value.selection);
        form.reset();
        onClose();
      } catch {
        // The selection stays visible alongside the mutation error.
      }
    },
  });
  const selected = useSelector(form.store, (state) => state.values.selection);
  const valid = options.some(({ value }) => value === selected);
  useUnsavedChanges(Boolean(selected) || busy);

  return (
    <RecordPanel title={title} busy={busy} onClose={onClose}>
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (valid && !busy) void form.handleSubmit();
        }}
      >
        <form.Field name="selection">
          {(field) => (
            <FieldSelect
              label={label}
              value={field.state.value}
              options={options}
              onChange={field.handleChange}
              disabled={busy}
            />
          )}
        </form.Field>
        <ErrorMessage error={error} />
        <Button type="submit" className="w-fit" disabled={!valid || busy}>
          {saveLabel}
        </Button>
      </form>
    </RecordPanel>
  );
}
