import { useId } from 'react';
import { Field } from '@base-ui/react/field';
import { Input } from './input';
export function MinutesField({
  label,
  value,
  onChange,
  disabled,
  description,
}: {
  label: string;
  value?: number | string | null;
  onChange: (value: number | null) => void;
  disabled: boolean;
  description?: string;
}) {
  const id = useId();
  return (
    <Field.Root disabled={disabled} className="grid gap-2">
      <Field.Label htmlFor={id} className="text-sm font-medium">
        {label}
      </Field.Label>
      <Input
        id={id}
        type="number"
        min={1}
        max={1440}
        step={1}
        value={value ?? ''}
        disabled={disabled}
        onChange={(event) => {
          const value = event.currentTarget.value;
          if (value === '') onChange(null);
          else {
            const number = Number(value);
            if (Number.isInteger(number) && number >= 1 && number <= 1440) onChange(number);
          }
        }}
      />
      {description && (
        <Field.Description className="m-0 text-xs text-muted-foreground">
          {description}
        </Field.Description>
      )}
    </Field.Root>
  );
}
