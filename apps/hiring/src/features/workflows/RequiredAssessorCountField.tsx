import { useTranslation } from '@umbrine/i18n';
import { FieldSelect } from '@umbrine/ui/components/field-select';

const options = Array.from({ length: 20 }, (_, index) => {
  const count = String(index + 1);
  return { value: count, label: count };
});

export function RequiredAssessorCountField({
  value,
  onChange,
  disabled,
}: {
  value: number;
  onChange: (count: number) => void;
  disabled?: boolean;
}) {
  const { t } = useTranslation('hiring');
  return (
    <FieldSelect
      label={t(($) => $['workflow.minimumAssessors'])}
      value={String(value)}
      options={options}
      onChange={(count) => onChange(Number(count))}
      disabled={disabled}
    />
  );
}
