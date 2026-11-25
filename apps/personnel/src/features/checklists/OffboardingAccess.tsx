import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { ChecklistWorkspace } from './api';

export function OffboardingAccess({
  access,
  cancelled,
  reviewCutoff,
}: {
  access: ChecklistWorkspace['membershipAccess'];
  cancelled: boolean;
  reviewCutoff: boolean;
}) {
  const { t } = useTranslation('personnel');
  const locale = useLocale();
  const scheduled = Boolean(access?.isActive && access.suspensionAt);
  const status = !access
    ? 'unlinked'
    : !access.isActive
      ? 'suspended'
      : scheduled
        ? 'scheduled'
        : 'active';

  return (
    <section
      aria-label={t(($) => $['offboarding.access.title'])}
      className="grid min-w-0 gap-1.5 rounded-lg border border-border px-3 py-2.5"
    >
      <div className="flex min-w-0 flex-wrap items-center gap-x-3 gap-y-1.5">
        <h3 className="m-0 text-sm font-medium">{t(($) => $['offboarding.access.title'])}</h3>
        <Badge variant="outline">{t(($) => $[`offboarding.access.${status}`])}</Badge>
        {access?.suspensionAt && (
          <time className="text-sm text-muted-foreground" dateTime={access.suspensionAt}>
            {t(($) => $['offboarding.access.cutoff'], {
              date: formatDateTime(access.suspensionAt, { timeZone: access.timeZoneId }, locale),
              zone: access.timeZoneId,
            })}
          </time>
        )}
      </div>
      {reviewCutoff && !cancelled && scheduled && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['offboarding.access.dateChangedFollowUp'])}
        </p>
      )}
      {cancelled && scheduled && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['offboarding.access.cancelledFollowUp'])}
        </p>
      )}
    </section>
  );
}
