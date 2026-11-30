import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useUnsavedChangesController } from '@umbrine/ui/components/unsaved-changes';
import { employmentApi, type EmploymentPeriod } from '../people/employment/api';
import { ChecklistPanel } from './ChecklistPanel';

export function OnboardingPanel({
  organizationSlug,
  personSlug,
  canMaintainPresets,
}: {
  organizationSlug: string;
  personSlug: string;
  canMaintainPresets: boolean;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('personnel');
  const query = useQuery({
    queryKey: ['person-employment', user.id, organizationSlug, personSlug],
    queryFn: () => employmentApi.get({ organizationSlug, personSlug }),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $['employment.loading'])}>
      {({ periods }) => (
        <OnboardingCases
          periods={periods.filter((period) => !period.existingSource)}
          organizationSlug={organizationSlug}
          personSlug={personSlug}
          canMaintainPresets={canMaintainPresets}
        />
      )}
    </QueryContent>
  );
}

function OnboardingCases({
  periods,
  organizationSlug,
  personSlug,
  canMaintainPresets,
}: {
  periods: EmploymentPeriod[];
  organizationSlug: string;
  personSlug: string;
  canMaintainPresets: boolean;
}) {
  const { t } = useTranslation('personnel');
  const locale = useLocale();
  const { confirm } = useUnsavedChangesController();
  const [selectedPeriod, setSelectedPeriod] = useState(periods[0]?.id);
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const format = (day: string) => dates.format(new Date(`${day}T00:00:00Z`));
  const period = periods.find((item) => item.id === selectedPeriod) ?? periods[0];
  return (
    <div className="grid gap-4">
      {periods.length > 1 && (
        <FieldSelect
          label={t(($) => $['onboarding.employmentPeriod'])}
          value={period?.id ?? ''}
          options={periods.map((item) => ({
            value: item.id,
            label: `${format(item.startOn)} – ${item.endOn ? format(item.endOn) : t(($) => $['employment.open'])}`,
          }))}
          onChange={(id) => {
            void confirm().then((accepted) => {
              if (accepted) setSelectedPeriod(id);
            });
          }}
        />
      )}
      <ChecklistPanel
        key={period?.id ?? 'none'}
        organizationSlug={organizationSlug}
        personSlug={personSlug}
        periodId={period?.id}
        canMaintainPresets={canMaintainPresets}
      />
    </div>
  );
}
