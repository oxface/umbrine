import { ApiError } from '@umbrine/api-client';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { LeaveStatus } from './LeaveList';
import { formatAbsenceDates } from './leave-presentation';
import { useLeaveRecord } from './useLeaveWorkspace';

export function CancelledLeaveDetails({
  organizationSlug,
  id,
  onClose,
}: {
  organizationSlug: string;
  id: string;
  onClose: () => void;
}) {
  const { t } = useTranslation('leave');
  const locale = useLocale();
  const query = useLeaveRecord(organizationSlug, id);
  const unavailable = <p className="m-0 text-sm">{t(($) => $.unavailable)}</p>;
  const error = query.error;
  const accessLost = error instanceof ApiError && [403, 404].includes(error.status);

  return (
    <RecordPanel title={t(($) => $.details)} onClose={onClose}>
      {accessLost ? (
        unavailable
      ) : (
        <QueryContent state={query} loading={t(($) => $.loading)}>
          {(absence) =>
            absence.kind === 'Leave' && absence.status === 'Cancelled' ? (
              <Card>
                <CardContent>
                  <dl className="m-0 grid grid-cols-2 gap-4 text-sm">
                    <div>
                      <dt className="text-muted-foreground">{t(($) => $.status)}</dt>
                      <dd className="m-0">
                        <LeaveStatus status={absence.status} />
                      </dd>
                    </div>
                    <div>
                      <dt className="text-muted-foreground">{t(($) => $.dates)}</dt>
                      <dd className="m-0">{formatAbsenceDates(locale, absence.period)}</dd>
                    </div>
                  </dl>
                </CardContent>
              </Card>
            ) : (
              unavailable
            )
          }
        </QueryContent>
      )}
    </RecordPanel>
  );
}
