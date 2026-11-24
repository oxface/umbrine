import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';

export function PendingSubmissionAge({
  asOf,
  submittedAt,
}: {
  asOf: string;
  submittedAt?: string | null;
}) {
  const locale = useLocale();
  const { t } = useTranslation('timeReporting');
  if (!submittedAt) return '—';

  const minutes = Math.max(0, Math.floor((Date.parse(asOf) - Date.parse(submittedAt)) / 60_000));
  const relative = new Intl.RelativeTimeFormat(locale);
  let age: string = t(($) => $.submittedJustNow);
  if (minutes >= 1440) age = relative.format(-Math.floor(minutes / 1440), 'day');
  else if (minutes >= 60) age = relative.format(-Math.floor(minutes / 60), 'hour');
  else if (minutes > 0) age = relative.format(-minutes, 'minute');

  return (
    <time dateTime={submittedAt} title={formatDateTime(submittedAt, undefined, locale)}>
      {age}
    </time>
  );
}
