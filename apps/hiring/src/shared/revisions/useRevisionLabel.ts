import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';

export function useRevisionLabel() {
  const { t } = useTranslation('hiring');
  const locale = useLocale();
  return (number: number | string, isDraft: boolean, changedAt?: string | null) =>
    [
      t(($) => $['revision'], { number }),
      t(($) => $[isDraft ? 'draft' : 'published']),
      changedAt &&
        t(($) => $[isDraft ? 'revisionUpdatedAt' : 'revisionPublishedAt'], {
          date: formatDateTime(changedAt, undefined, locale),
        }),
    ]
      .filter(Boolean)
      .join(' · ');
}
