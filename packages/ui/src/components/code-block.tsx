import { useState } from 'react';
import { CheckIcon, CopyIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from './button';

export function CodeBlock({ code, language }: { code: string; language?: string }) {
  const { t } = useTranslation('common');
  const [result, setResult] = useState<{ code: string; copied: boolean }>();
  const copied = result?.code === code && result.copied;
  const failed = result?.code === code && !result.copied;
  return (
    <figure
      data-slot="code-block"
      className="m-0 min-w-0 overflow-hidden rounded-lg border border-border bg-muted/40"
    >
      <div className="flex items-center justify-between gap-3 border-b border-border px-3 py-1.5">
        <span className="font-mono text-xs text-muted-foreground">
          {language ?? t(($) => $['code.label'])}
        </span>
        <Button
          size="sm"
          variant="ghost"
          onClick={async () => {
            try {
              await navigator.clipboard.writeText(code);
              setResult({ code, copied: true });
            } catch {
              setResult({ code, copied: false });
            }
          }}
        >
          {copied ? <CheckIcon aria-hidden="true" /> : <CopyIcon aria-hidden="true" />}
          {copied ? t(($) => $['code.copied']) : t(($) => $['code.copy'])}
        </Button>
      </div>
      <pre className="m-0! overflow-x-auto rounded-none! bg-transparent! p-4">
        <code className={language ? `language-${language}` : undefined}>{code}</code>
      </pre>
      <span
        role="status"
        className={failed ? 'block px-3 pb-2 text-xs text-destructive' : 'sr-only'}
      >
        {failed ? t(($) => $['code.copyFailed']) : copied ? t(($) => $['code.copied']) : ''}
      </span>
    </figure>
  );
}
