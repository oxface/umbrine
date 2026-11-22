import { useId, useState } from 'react';
import { UploadIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { buttonVariants } from '@umbrine/ui/components/button';

export const maxMarkdownLength = 250_000;

export function MarkdownFileInput({
  disabled,
  onImport,
  onReadingChange,
}: {
  disabled: boolean;
  onImport: (markdown: string) => void;
  onReadingChange: (reading: boolean) => void;
}) {
  const { t } = useTranslation('handbook');
  const labelId = useId();
  const errorId = useId();
  const [error, setError] = useState('');

  async function read(file: File) {
    setError('');
    if (!/\.(md|markdown)$/i.test(file.name)) {
      setError(t(($) => $.invalidMarkdownFile));
      return;
    }
    // A UTF-8 sequence uses at most four bytes per retained character.
    if (file.size > maxMarkdownLength * 4) {
      setError(t(($) => $.markdownTooLong));
      return;
    }
    onReadingChange(true);
    try {
      const markdown = await file.text();
      if (markdown.length > maxMarkdownLength) setError(t(($) => $.markdownTooLong));
      else onImport(markdown);
    } catch {
      setError(t(($) => $.markdownReadFailed));
    } finally {
      onReadingChange(false);
    }
  }

  return (
    <div className="relative flex flex-col items-end gap-1">
      <label
        htmlFor={labelId}
        className={buttonVariants({
          variant: 'outline',
          size: 'sm',
          className:
            'cursor-pointer focus-within:ring-2 focus-within:ring-ring has-disabled:cursor-default has-disabled:opacity-50',
        })}
      >
        <UploadIcon aria-hidden="true" />
        {t(($) => $.upload)}
        <input
          id={labelId}
          type="file"
          accept=".md,.markdown,text/markdown"
          className="sr-only"
          disabled={disabled}
          aria-describedby={error ? errorId : undefined}
          onChange={(event) => {
            const file = event.currentTarget.files?.item(0);
            event.currentTarget.value = '';
            if (file) void read(file);
          }}
        />
      </label>
      {error && (
        <p id={errorId} role="alert" className="m-0 text-xs text-destructive">
          {error}
        </p>
      )}
    </div>
  );
}
