import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { LeaveStatus } from './LeaveList';
import type { AbsenceDetail, AbsenceWorkspace } from './api';
import { formatAbsenceDates, kindLabels } from './leave-presentation';

export function AbsenceSummary({
  absence,
  participants,
  personName,
}: {
  absence: AbsenceDetail;
  participants: AbsenceWorkspace['participants'];
  personName?: string;
}) {
  const { t } = useTranslation('leave');
  const locale = useLocale();
  const names = new Map(participants.map(({ userId, displayName }) => [userId, displayName]));
  const coveringName = absence.coveringUserId && names.get(absence.coveringUserId);
  const coverage =
    absence.coverageDecision === 'Accepted'
      ? 'coverageAccepted'
      : absence.coverageDecision === 'Declined'
        ? 'coverageDeclined'
        : absence.status === 'Pending'
          ? 'waiting'
          : undefined;

  return (
    <Card>
      <CardContent className="grid gap-5">
        <dl className="m-0 grid grid-cols-2 items-start gap-4 text-sm">
          {personName && (
            <div>
              <dt className="text-muted-foreground">{t(($) => $.person)}</dt>
              <dd className="m-0 wrap-break-word">{personName}</dd>
            </div>
          )}
          <div>
            <dt className="text-muted-foreground">{t(($) => $.type)}</dt>
            <dd className="m-0">{t(($) => $[kindLabels[absence.kind]])}</dd>
          </div>
          <div>
            <dt className="text-muted-foreground">{t(($) => $.status)}</dt>
            <dd className="m-0">
              <LeaveStatus status={absence.status} />
            </dd>
          </div>
          <div>
            <dt className="text-muted-foreground">{t(($) => $.dates)}</dt>
            <dd className="m-0">
              {formatAbsenceDates(locale, absence.period)}
              {!absence.period.endOn && ` · ${t(($) => $.ongoing)}`}
            </dd>
          </div>
          <div>
            <dt className="text-muted-foreground">{t(($) => $.quantity)}</dt>
            <dd className="m-0">
              {absence.period.hours !== null
                ? t(($) => $.hoursAmount, {
                    hours: formatNumber(Number(absence.period.hours), locale),
                  })
                : t(($) => $.fullDays)}
            </dd>
          </div>
          <div>
            <dt className="text-muted-foreground">{t(($) => $.payment)}</dt>
            <dd className="m-0">{t(($) => $[absence.isPaid ? 'paid' : 'unpaid'])}</dd>
          </div>
        </dl>
        {absence.kind === 'Leave' && absence.description && (
          <div className="grid gap-2 border-t border-border pt-4">
            <h3 className="m-0 text-sm font-semibold">{t(($) => $.description)}</h3>
            <p className="m-0 text-sm wrap-break-word whitespace-pre-wrap">{absence.description}</p>
          </div>
        )}
        {absence.kind === 'Leave' && (
          <div className="grid gap-4 border-t border-border pt-4">
            <div className="grid gap-2">
              <h3 className="m-0 text-sm font-semibold">{t(($) => $.approvers)}</h3>
              <ul className="m-0 grid list-none gap-2 p-0 text-sm">
                {absence.approverUserIds.map((id) => {
                  const decision = absence.approvalDecisions?.find((item) => item.userId === id);
                  const status =
                    decision?.decision === 'Declined'
                      ? 'rejected'
                      : absence.approvedUserIds.includes(id)
                        ? 'approved'
                        : absence.status === 'Pending'
                          ? 'waiting'
                          : undefined;
                  return (
                    <li key={id} className="min-w-0">
                      <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
                        <span className="wrap-break-word">
                          {names.get(id) ?? t(($) => $.memberUnavailable)}
                        </span>
                        {status && (
                          <Badge variant={status === 'rejected' ? 'destructive' : 'outline'}>
                            {t(($) => $[status])}
                          </Badge>
                        )}
                      </div>
                      {decision?.description && (
                        <p className="mt-1 mb-0 text-sm wrap-break-word whitespace-pre-wrap text-muted-foreground">
                          {decision.description}
                        </p>
                      )}
                    </li>
                  );
                })}
              </ul>
            </div>
            {absence.coveringUserId && (
              <div className="grid gap-2">
                <h3 className="m-0 text-sm font-semibold">{t(($) => $.coverer)}</h3>
                <div className="flex flex-wrap items-center gap-x-2 gap-y-1 text-sm">
                  <span className="wrap-break-word">
                    {coveringName || t(($) => $.memberUnavailable)}
                  </span>
                  {coverage && <Badge variant="outline">{t(($) => $[coverage])}</Badge>}
                </div>
              </div>
            )}
          </div>
        )}
      </CardContent>
    </Card>
  );
}
