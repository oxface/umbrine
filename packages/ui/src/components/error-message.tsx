import { useLocale, problemMessage } from '@umbrine/i18n';
export function ErrorMessage({ error }: { error: Error | null }) {
  const locale = useLocale();
  const text =
    error && 'status' in error && 'code' in error
      ? problemMessage(typeof error.code === 'string' ? error.code : undefined, locale)
      : error?.message;
  return error ? (
    <p className="my-3 text-sm text-destructive" role="alert">
      {text}
    </p>
  ) : null;
}
