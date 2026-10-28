import { useLocale } from '@umbrine/i18n';
import { describeError } from '../lib/error-message';

export function ErrorMessage({ error }: { error: Error | null }) {
  const locale = useLocale();
  if (!error) return null;
  return (
    <p className="my-3 text-sm text-destructive" role="alert">
      {describeError(error, locale)}
    </p>
  );
}
