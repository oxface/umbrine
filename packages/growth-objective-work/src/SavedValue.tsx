import { useTranslation } from '@umbrine/i18n';

export function SavedValue({ label, value }: { label: string; value?: string | null }) {
  const { t } = useTranslation('roadmap');
  return (
    <div className="min-w-0 space-y-1">
      <dt className="text-sm font-medium text-muted-foreground">{label}</dt>
      <dd className="whitespace-pre-wrap wrap-break-word">{value || t(($) => $.noValue)}</dd>
    </div>
  );
}
