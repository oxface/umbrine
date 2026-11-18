import { useTranslation } from '@umbrine/i18n';
import { CheckIcon, CloudOffIcon, CircleDotIcon } from 'lucide-react';
import { cn } from 'cn';
import { Spinner } from './spinner';

export function SaveStatus({
  state,
  label,
}: {
  state: 'saved' | 'saving' | 'unsaved' | 'error';
  label?: string;
}) {
  const { t } = useTranslation('common');
  const Icon =
    state === 'saving'
      ? Spinner
      : state === 'error'
        ? CloudOffIcon
        : state === 'unsaved'
          ? CircleDotIcon
          : CheckIcon;
  const text = {
    saved: t(($) => $['save-status.saved']),
    saving: t(($) => $['save-status.saving']),
    unsaved: t(($) => $['save-status.unsaved']),
    error: t(($) => $['save-status.error']),
  }[state];
  return (
    <span
      role="status"
      data-save-state={state}
      aria-live="polite"
      aria-atomic="true"
      className={cn(
        'inline-flex shrink-0 items-center gap-1.5 rounded-full bg-muted px-3 py-1 text-xs text-muted-foreground',
        state === 'error' && 'bg-destructive/10 text-destructive',
      )}
    >
      <Icon
        aria-hidden="true"
        className={cn('size-3.5', state === 'saving' && 'animate-spin motion-reduce:animate-none')}
      />
      {label ?? text}
    </span>
  );
}
