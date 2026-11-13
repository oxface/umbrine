import { useState, type ComponentProps, type ReactNode } from 'react';
import { Field } from '@base-ui/react/field';
import { useTranslation } from '@umbrine/i18n';
import { cn } from 'cn';
import { ToggleGroup, ToggleGroupItem } from './toggle-group';
import { Markdown } from './markdown';
import { Textarea } from './textarea';
import type { TextField } from './text-field';

export function MarkdownField({
  label,
  value,
  onChange,
  onBlur,
  name,
  error,
  disabled,
  maxLength,
  rows = 6,
  description,
  className,
  actions,
  defaultPreview = false,
}: ComponentProps<typeof TextField> & { actions?: ReactNode; defaultPreview?: boolean }) {
  const { t } = useTranslation('common');
  const [preview, setPreview] = useState(defaultPreview);
  const showPreview = disabled || preview;
  return (
    <Field.Root
      name={name}
      invalid={Boolean(error)}
      disabled={disabled}
      className={cn('grid min-w-0 gap-3', className)}
    >
      <div className="flex flex-wrap items-center justify-between gap-2">
        <Field.Label className="text-sm font-medium">{label}</Field.Label>
        <div
          role="group"
          aria-label={t(($) => $['markdown.controls'], { field: label })}
          className="flex flex-wrap items-center gap-1"
        >
          {!disabled && (
            <ToggleGroup
              aria-label={t(($) => $['markdown.controls'], { field: label })}
              value={[preview ? 'preview' : 'edit']}
              onValueChange={(values) => {
                if (values.length) setPreview(values[0] === 'preview');
              }}
            >
              <ToggleGroupItem value="edit">{t(($) => $['markdown.edit'])}</ToggleGroupItem>
              <ToggleGroupItem value="preview">{t(($) => $['markdown.preview'])}</ToggleGroupItem>
            </ToggleGroup>
          )}
          {actions}
        </div>
      </div>
      <div hidden={showPreview}>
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
      </div>
      {showPreview && (
        <section
          aria-label={t(($) => $['markdown.previewLabel'], { field: label })}
          className="min-h-24 rounded-md border border-border bg-background p-3"
        >
          {value ? (
            <Markdown>{value}</Markdown>
          ) : (
            <p className="m-0 text-sm text-muted-foreground">{t(($) => $['markdown.empty'])}</p>
          )}
        </section>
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
