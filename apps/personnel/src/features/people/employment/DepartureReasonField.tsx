import type { components } from '@umbrine/api-client/schema';
import { useTranslation } from '@umbrine/i18n';
import { FieldSelect } from '@umbrine/ui/components/field-select';

export type DepartureReason = NonNullable<components['schemas']['DepartureReason']>;

const reasons: readonly DepartureReason[] = [
  'Resignation',
  'PerformanceDismissal',
  'ConductDismissal',
  'Redundancy',
  'ContractExpiry',
  'MutualAgreement',
  'Retirement',
  'Other',
];

export function DepartureReasonField({
  value,
  onChange,
  general,
  disabled,
}: {
  value: DepartureReason | null;
  onChange: (reason: DepartureReason | null) => void;
  general?: boolean;
  disabled?: boolean;
}) {
  const { t } = useTranslation('personnel');
  const options = reasons.map((reason) => ({
    value: reason,
    label: t(($) => $[`employment.departure.${reason}`]),
  }));

  return (
    <FieldSelect
      label={t(($) => $['employment.departureReason'])}
      value={value ?? ''}
      options={
        general
          ? [{ value: '', label: t(($) => $['offboarding.anyDeparture']) }, ...options]
          : options
      }
      onChange={(selected) => onChange(reasons.find((reason) => reason === selected) ?? null)}
      disabled={disabled}
    />
  );
}
