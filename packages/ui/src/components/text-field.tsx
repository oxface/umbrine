import { cn } from 'cn';
import { Field } from '@base-ui/react/field';
import { Input } from './input';
import { Textarea } from './textarea';

// Native Field owns control/label association; text content never becomes part of its label.
export function TextField({
  label,
  value,
  onChange,
  disabled,
  maxLength,
  rows,
  description,
  className,
}: {
  label: string;
  value: string;
  onChange: (value: string) => void;
  disabled?: boolean;
  maxLength?: number;
  rows?: number;
  description?: string;
  className?: string;
}) {
  return (
    <Field.Root className={cn('grid min-w-0 gap-2', className)} disabled={disabled}>
      <Field.Label className="min-w-0 wrap-break-word text-sm font-medium">{label}</Field.Label>
      {rows === undefined ? (
        <Input
          value={value}
          maxLength={maxLength}
          disabled={disabled}
          onChange={(event) => onChange(event.target.value)}
        />
      ) : (
        <Field.Control
          render={<Textarea rows={rows} />}
          value={value}
          maxLength={maxLength}
          disabled={disabled}
          onValueChange={onChange}
        />
      )}
      {description && (
        <Field.Description className="m-0 text-xs text-muted-foreground">
          {description}
        </Field.Description>
      )}
    </Field.Root>
  );
}
