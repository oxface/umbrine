import { Link } from '@tanstack/react-router';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Alert, AlertDescription, AlertTitle } from '@umbrine/ui/components/alert';
import type { ChecklistProbationWarning as Warning } from './api';

export function ChecklistProbationWarning({
  organizationSlug,
  warning,
}: {
  organizationSlug: string;
  warning: Warning;
}) {
  const { t } = useTranslation('personnel');
  const locale = useLocale();
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });

  return (
    <Alert>
      <AlertTitle>{t(($) => $['checklistDates.probationWarning'])}</AlertTitle>
      <AlertDescription className="grid gap-2">
        <p>
          {t(($) => $['checklistDates.probationWarningBody'], {
            date: dates.format(new Date(`${warning.caseStartOn}T00:00:00Z`)),
          })}
        </p>
        <Link
          to="/organizations/$organizationSlug/probation/$caseId"
          params={{ organizationSlug, caseId: warning.caseId }}
          className="w-fit text-primary hover:underline"
        >
          {t(($) => $['checklistDates.probationOpen'])}
        </Link>
      </AlertDescription>
    </Alert>
  );
}
