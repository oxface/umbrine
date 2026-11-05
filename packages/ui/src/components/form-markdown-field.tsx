import type { ComponentProps } from 'react';
import { MarkdownField } from './markdown-field';
import type { TextFormField } from './form-text-field';

export function FormMarkdownField({
  field,
  ...props
}: Omit<
  ComponentProps<typeof MarkdownField>,
  'value' | 'onChange' | 'onBlur' | 'name' | 'error'
> & { field: TextFormField }) {
  const error = field.state.meta.isTouched
    ? field.state.meta.errors.filter((item): item is string => typeof item === 'string').join(' ')
    : undefined;
  return (
    <MarkdownField
      {...props}
      name={field.name}
      value={field.state.value}
      onChange={field.handleChange}
      onBlur={field.handleBlur}
      error={error || undefined}
    />
  );
}
