import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { buttonVariants } from '@umbrine/ui/components/button';
import type { ReviewPreparationInboxItem } from './inbox-item';
import { reviewScheduleLink } from '@/app/growth-links';

export function InboxReviewPreparationTask({
  organizationSlug,
  item,
}: {
  organizationSlug: string;
  item: ReviewPreparationInboxItem;
}) {
  const { t } = useTranslation('performanceReviews');
  const locale = useLocale();
  const { personSlug, targetOn, isOverdue } = item.preparation;
  const target = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(
    new Date(targetOn),
  );
  const href = reviewScheduleLink(organizationSlug, personSlug);

  return (
    <div className="grid justify-items-start gap-4">
      <Badge variant={isOverdue ? 'destructive' : 'secondary'}>
        {t(($) => $[isOverdue ? 'Overdue' : 'PreparationDue'])}
      </Badge>
      <div>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.reviewTargetOn)}</p>
        <p className="m-0 mt-1 font-medium">{target}</p>
      </div>
      <a className={buttonVariants()} href={href}>
        {t(($) => $.openReviewSchedule)}
      </a>
    </div>
  );
}
