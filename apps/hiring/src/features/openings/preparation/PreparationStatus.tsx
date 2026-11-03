import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { Preparation } from './api';
export function PreparationStatus({ preparation }: { preparation: Preparation }) {
  const { t } = useTranslation('hiring');
  const locale = useLocale();
  return (
    <div className="grid gap-2" aria-label={t(($) => $['preparation.status'])}>
      <div>
        <Badge variant={preparation.status === 'Reviewed' ? 'secondary' : 'outline'}>
          {t(($) => $[`preparation.status.${preparation.status}`])}
        </Badge>
      </div>
      {preparation.lastReview && (
        <p className="m-0 text-xs text-muted-foreground">
          {t(($) => $['preparation.reviewedBy'], { name: preparation.lastReview.reviewerName })}{' '}
          <time dateTime={preparation.lastReview.reviewedAt}>
            {formatDateTime(preparation.lastReview.reviewedAt, undefined, locale)}
          </time>
        </p>
      )}
    </div>
  );
}
