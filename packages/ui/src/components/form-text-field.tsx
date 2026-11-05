import type { ComponentProps } from 'react';
import { TextField } from './text-field';

export type TextFormField = {
  name: string;
  state: { value: string; meta: { isTouched: boolean; errors: readonly unknown[] } };
  handleChange: (value: string) => void;
  handleBlur: () => void;
};

// A small structural contract keeps presentation independent of an application's form type.
export function FormTextField({
  field,
  ...props
}: Omit<ComponentProps<typeof TextField>, 'value' | 'onChange' | 'onBlur' | 'name' | 'error'> & {
  field: TextFormField;
}) {
  const error = field.state.meta.isTouched
    ? field.state.meta.errors.filter((item): item is string => typeof item === 'string').join(' ')
    : undefined;
  return (
    <TextField
      {...props}
      name={field.name}
      value={field.state.value}
      onChange={field.handleChange}
      onBlur={field.handleBlur}
      error={error || undefined}
    />
  );
}
