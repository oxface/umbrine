import { cn } from 'cn';
import { Field } from '@base-ui/react/field';
import { Input } from './input';
import { Textarea } from './textarea';

// Native Field owns control/label association; text content never becomes part of its label.
export function TextField({
  label,
  labelHidden = false,
  value,
  onChange,
  onBlur,
  name,
  error,
  disabled,
  maxLength,
  list,
  rows,
  type,
  min,
  max,
  step,
  description,
  className,
}: {
  label: string;
  labelHidden?: boolean;
  value: string;
  onChange: (value: string) => void;
  onBlur?: () => void;
  name?: string;
  error?: string;
  disabled?: boolean;
  maxLength?: number;
  list?: string;
  rows?: number;
  type?: 'text' | 'number' | 'date' | 'time' | 'month';
  min?: string;
  max?: string;
  step?: string;
  description?: string;
  className?: string;
}) {
  return (
    <Field.Root
      name={name}
      invalid={Boolean(error)}
      className={cn('grid min-w-0 gap-2', className)}
      disabled={disabled}
    >
      <Field.Label
        className={cn('min-w-0 wrap-break-word text-sm font-medium', labelHidden && 'sr-only')}
      >
        {label}
      </Field.Label>
      {rows === undefined ? (
        <Input
          type={type}
          min={min}
          max={max}
          step={step}
          name={name}
          onBlur={onBlur}
          aria-invalid={Boolean(error)}
          value={value}
          maxLength={maxLength}
          list={list}
          disabled={disabled}
          onChange={(event) => onChange(event.target.value)}
        />
      ) : (
        <Field.Control
          render={<Textarea rows={rows} />}
          name={name}
          onBlur={onBlur}
          aria-invalid={Boolean(error)}
          value={value}
          maxLength={maxLength}
          disabled={disabled}
          onValueChange={onChange}
        />
      )}
      {error && (
        <Field.Error match={Boolean(error)} className="text-sm text-destructive">
          {error}
        </Field.Error>
      )}
      {description && (
        <Field.Description className="m-0 text-xs text-muted-foreground">
          {description}
        </Field.Description>
      )}
    </Field.Root>
  );
}
