import { useId } from 'react';
import { Input } from '@umbrine/ui/components/input';
export function BlueprintMinutesField({
  label,
  value,
  onChange,
  disabled,
}: {
  label: string;
  value?: number | string | null;
  onChange: (value: number | null) => void;
  disabled: boolean;
}) {
  const id = useId();
  return (
    <div className="grid gap-2">
      <label htmlFor={id}>{label}</label>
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
    </div>
  );
}
