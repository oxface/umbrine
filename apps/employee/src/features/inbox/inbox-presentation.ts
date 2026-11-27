import { useLocale, useTranslation } from '@umbrine/i18n';
import { formatAbsenceDates } from '../leave/leave-presentation';
import type { InboxItem } from './inbox-item';

const growthOrigin = (import.meta.env.VITE_GROWTH_ORIGIN as string | undefined)?.replace(
  /\/+$/,
  '',
);

export function growthOrganizationPath(organizationSlug: string) {
  return `${growthOrigin ?? ''}/organizations/${encodeURIComponent(organizationSlug)}`;
}

export function useInboxTaskLabels() {
  const { t } = useTranslation('employee');
  const locale = useLocale();
  return (item: InboxItem) => ({
    action: t(($) => $[item.action]),
    title: item.kind === 'leave' ? item.displayName : item.title || t(($) => $.untitledObjective),
    stage: item.kind === 'assessment' ? item.assessment.stageName : undefined,
    person:
      item.kind !== 'leave' && item.kind !== 'review-preparation' && item.action !== 'ReviseClaim'
        ? item.displayName
        : undefined,
    dates:
      item.kind === 'leave'
        ? formatAbsenceDates(locale, item.leave)
        : item.kind === 'expert'
          ? formatAbsenceDates(locale, { startOn: item.expert.startsOn, endOn: item.expert.endsOn })
          : undefined,
  });
}
