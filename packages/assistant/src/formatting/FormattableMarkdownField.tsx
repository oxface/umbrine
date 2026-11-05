import { useState, type ComponentProps } from 'react';
import { SparklesIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { FormMarkdownField } from '@umbrine/ui/components/form-markdown-field';
import { Button } from '@umbrine/ui/components/button';
import { TextFormattingDialog } from './TextFormattingDialog';
import type { FormatText } from './useTextFormatting';

export function FormattableMarkdownField({
  onFormat,
  formattingDisabled = false,
  ...props
}: ComponentProps<typeof FormMarkdownField> & {
  onFormat: FormatText;
  formattingDisabled?: boolean;
}) {
  const { t } = useTranslation('assistant');
  const [sourceText, setSourceText] = useState<string | null>(null);
  return (
    <>
      <FormMarkdownField
        {...props}
        actions={
          !props.disabled && (
            <Button
              variant="outline"
              size="sm"
              disabled={formattingDisabled || !props.field.state.value.trim()}
              title={formattingDisabled ? t(($) => $['saveFirst']) : undefined}
              onClick={() => setSourceText(props.field.state.value)}
            >
              <SparklesIcon aria-hidden="true" />
              {t(($) => $['formatting.action'])}
            </Button>
          )
        }
      />
      {sourceText !== null && (
        <TextFormattingDialog
          label={props.label}
          sourceText={sourceText}
          currentText={props.field.state.value}
          disabled={props.disabled}
          maxLength={props.maxLength}
          onFormat={onFormat}
          onApply={(markdown) => {
            props.field.handleChange(markdown);
            props.field.handleBlur();
            setSourceText(null);
          }}
          onClose={() => setSourceText(null)}
        />
      )}
    </>
  );
}
