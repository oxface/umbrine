import { useLocale, useTranslation } from '@umbrine/i18n';
import { buttonVariants } from '@umbrine/ui/components/button';
import { Progress } from '@umbrine/ui/components/progress';
import type { AssessmentInboxItem } from './inbox-item';
import { reviewAssessmentLink } from '@/app/growth-links';

export function InboxAssessmentTask({
  organizationSlug,
  item,
}: {
  organizationSlug: string;
  item: AssessmentInboxItem;
}) {
  const { t } = useTranslation('employee');
  const locale = useLocale();
  const { assessment } = item;
  const skillCount = Number(assessment.skillCount);
  const recorded = Number(assessment.recordedCount);
  return (
    <div className="space-y-4">
      <div className="space-y-1 text-sm">
        <p>{assessment.stageName}</p>
        {assessment.dueOn && (
          <p className="text-muted-foreground">
            {t(($) => $.assessmentDue, {
              date: new Intl.DateTimeFormat(locale, {
                dateStyle: 'medium',
                timeZone: 'UTC',
              }).format(new Date(assessment.dueOn)),
            })}
          </p>
        )}
        <p>
          {assessment.needsRevision
            ? t(($) => $.assessmentRevision, { count: skillCount })
            : t(($) => $.assessmentProgress, {
                recorded,
                total: skillCount,
              })}
        </p>
      </div>
      {!assessment.needsRevision && skillCount > 0 && (
        <Progress
          aria-label={t(($) => $.recordedSkills)}
          className="max-w-md"
          value={recorded}
          max={skillCount}
        />
      )}
      <a
        className={buttonVariants()}
        href={reviewAssessmentLink(organizationSlug, assessment.reviewId, item.id)}
      >
        {t(($) => $.resumeAssessment)}
      </a>
    </div>
  );
}
