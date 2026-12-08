import { useId, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from '@umbrine/ui/components/alert-dialog';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  closeReportingMonth,
  reportingCoverageKey,
  type PersonReportingCoverage,
  type ReportingMonthReadiness,
} from './api';

function missingHours(readiness: ReportingMonthReadiness, countPendingLeave: boolean) {
  return Math.max(
    0,
    Math.round(
      (Number(readiness.expectedHours) -
        Number(readiness.approvedWorkHours) -
        Number(readiness.acceptedAbsenceHours) -
        (countPendingLeave ? Number(readiness.pendingLeaveHours) : 0)) *
        100,
    ) / 100,
  );
}

function requiresReview(readiness: ReportingMonthReadiness) {
  return (
    readiness.hasIncompleteReviews || readiness.hasPendingOvertime || readiness.hasUnmappedAbsence
  );
}

export function ReportingMonthClosureCell({
  organizationSlug,
  month,
  person,
  canClose,
}: {
  organizationSlug: string;
  month: string;
  person: PersonReportingCoverage;
  canClose: boolean;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  if (person.closing) {
    const closedDate = new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }).format(
      new Date(person.closing.closedAt),
    );
    const provisionalHours = Number(person.closing.provisionalLeaveHours);
    return (
      <div className="space-y-1.5">
        <Badge variant="secondary">{t(($) => $.monthClosed)}</Badge>
        <p className="m-0 text-xs text-muted-foreground">{closedDate}</p>
        {provisionalHours > 0 && (
          <p className="m-0 text-xs text-muted-foreground">
            {t(($) => $.closureProvisionalLeave, { hours: formatNumber(provisionalHours, locale) })}
          </p>
        )}
      </div>
    );
  }
  if (!person.readiness) return null;

  const requiresAttention =
    requiresReview(person.readiness) ||
    missingHours(person.readiness, person.canCountPendingLeave) > 0;
  const status = requiresAttention
    ? 'monthNeedsAttention'
    : missingHours(person.readiness, false) > 0
      ? 'monthReadyWithLeave'
      : 'monthReady';
  return (
    <div className="flex flex-wrap items-center gap-2">
      <Badge variant="outline">{t(($) => $[status])}</Badge>
      {canClose && (
        <MonthClosureDialog
          organizationSlug={organizationSlug}
          month={month}
          personId={person.personId}
          personName={person.personName}
          readiness={person.readiness}
          canCountPendingLeave={person.canCountPendingLeave}
        />
      )}
    </div>
  );
}

function MonthClosureDialog({
  organizationSlug,
  month,
  personId,
  personName,
  readiness,
  canCountPendingLeave: pendingLeaveCountable,
}: {
  organizationSlug: string;
  month: string;
  personId: string;
  personName: string;
  readiness: ReportingMonthReadiness;
  canCountPendingLeave: boolean;
}) {
  const { t } = useTranslation('timeReporting');
  const { user } = useAccount();
  const locale = useLocale();
  const queryClient = useQueryClient();
  const checkboxId = useId();
  const [open, setOpen] = useState(false);
  const [countPendingLeave, setCountPendingLeave] = useState(false);
  const close = useMutation({
    mutationFn: () => closeReportingMonth(organizationSlug, personId, month, countPendingLeave),
    meta: { errorDisplay: 'inline' },
    onSuccess: () => setOpen(false),
    onSettled: () =>
      queryClient.invalidateQueries({ queryKey: reportingCoverageKey(user.id, organizationSlug) }),
  });
  const hours = (value: number) => formatNumber(value, locale);
  const remaining = missingHours(readiness, countPendingLeave);
  const pending = Number(readiness.pendingLeaveHours);
  const monthName = new Intl.DateTimeFormat(locale, {
    month: 'long',
    year: 'numeric',
    timeZone: 'UTC',
  }).format(new Date(`${month}T00:00:00Z`));

  return (
    <AlertDialog
      open={open}
      onOpenChange={(next, event) => {
        if (!next && close.isPending) {
          event.cancel();
          return;
        }
        if (next) {
          close.reset();
          setCountPendingLeave(false);
        }
        setOpen(next);
      }}
    >
      <AlertDialogTrigger render={<Button variant="outline" size="sm" />}>
        {t(($) => $.reviewClosure)}
      </AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>
            {t(($) => $.closePersonMonth, { person: personName })}
          </AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $.closeMonthDescription, { month: monthName })}
          </AlertDialogDescription>
        </AlertDialogHeader>
        <dl className="grid grid-cols-[1fr_auto] gap-x-4 gap-y-1 text-sm">
          <dt>{t(($) => $.expectedHours)}</dt>
          <dd className="m-0 tabular-nums">{hours(Number(readiness.expectedHours))}</dd>
          <dt>{t(($) => $.approvedWorkHours)}</dt>
          <dd className="m-0 tabular-nums">{hours(Number(readiness.approvedWorkHours))}</dd>
          <dt>{t(($) => $.acceptedAbsenceHours)}</dt>
          <dd className="m-0 tabular-nums">{hours(Number(readiness.acceptedAbsenceHours))}</dd>
        </dl>
        {pending > 0 && pendingLeaveCountable && (
          <label htmlFor={checkboxId} className="flex items-center gap-3 text-sm">
            <Checkbox
              id={checkboxId}
              checked={countPendingLeave}
              disabled={close.isPending}
              onCheckedChange={setCountPendingLeave}
            />
            {t(($) => $.countPendingLeave, { hours: hours(pending) })}
          </label>
        )}
        {pending > 0 && !pendingLeaveCountable && remaining > 0 && (
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $.closurePendingLeaveOwnMonth)}
          </p>
        )}
        {(requiresReview(readiness) || remaining > 0) && (
          <ul className="m-0 space-y-1 pl-5 text-sm text-muted-foreground">
            {remaining > 0 && (
              <li>{t(($) => $.closureHoursMissing, { hours: hours(remaining) })}</li>
            )}
            {readiness.hasIncompleteReviews && <li>{t(($) => $.closureWorkIncomplete)}</li>}
            {readiness.hasPendingOvertime && <li>{t(($) => $.closureOvertimePending)}</li>}
            {readiness.hasUnmappedAbsence && <li>{t(($) => $.closureAbsenceUnmapped)}</li>}
          </ul>
        )}
        <ErrorMessage error={close.error} />
        <AlertDialogFooter>
          <AlertDialogCancel disabled={close.isPending}>{t(($) => $.cancel)}</AlertDialogCancel>
          <AlertDialogAction
            type="button"
            disabled={close.isPending || remaining > 0 || requiresReview(readiness)}
            onClick={() => close.mutate()}
          >
            {t(($) => $.closeMonth)}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
