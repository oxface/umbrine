import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
function record(value: unknown): Record<string, unknown> | null {
  return value && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : null;
}
export function OpeningPreparationHistory({ payload }: { payload: unknown }) {
  const { t } = useTranslation('hiring');
  const locale = useLocale();
  const preparation = record(record(payload)?.Preparation);
  if (!preparation) return null;
  const coordinator = record(preparation.Coordinator);
  const reviewer = record(preparation.Reviewer);
  const review = record(preparation.LastReview);
  return (
    <div className="grid gap-3 text-sm">
      <p className="m-0">
        {t(($) => $['preparation.coordinator'])}:{' '}
        {typeof coordinator?.DisplayName === 'string'
          ? coordinator.DisplayName
          : t(($) => $['preparation.unassigned'])}
      </p>
      <p className="m-0">
        {t(($) => $['preparation.reviewer'])}:{' '}
        {typeof reviewer?.DisplayName === 'string'
          ? reviewer.DisplayName
          : t(($) => $['preparation.unassigned'])}
      </p>
      {typeof review?.ReviewerName === 'string' && (
        <p className="m-0">
          {t(($) => $['preparation.reviewedBy'], { name: review.ReviewerName })}{' '}
          {typeof review.ReviewedAt === 'string' && (
            <time dateTime={review.ReviewedAt}>
              {formatDateTime(review.ReviewedAt, undefined, locale)}
            </time>
          )}
        </p>
      )}
      {typeof review?.Comment === 'string' && review.Comment && (
        <p className="m-0 whitespace-pre-wrap">{review.Comment}</p>
      )}
    </div>
  );
}
