import { useLocale } from '@umbrine/i18n';
import { describeError } from '../lib/error-message';
import { Alert, AlertDescription } from './alert';

export function ErrorMessage({ error }: { error: Error | null }) {
  const locale = useLocale();
  if (!error) return null;
  return (
    <Alert variant="destructive" className="my-3 p-3">
      <AlertDescription>{describeError(error, locale)}</AlertDescription>
    </Alert>
  );
}
