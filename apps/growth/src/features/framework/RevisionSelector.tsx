import { useTranslation } from '@umbrine/i18n';
import { FieldSelect } from '@umbrine/ui/components/field-select';
export function RevisionSelector({
  revisions,
  selected,
  onChange,
  disabled,
}: {
  revisions: (number | string)[];
  selected?: number;
  onChange: (revision?: number) => void;
  disabled?: boolean;
}) {
  const { t } = useTranslation('growth');
  return (
    <FieldSelect
      label={t(($) => $.existingRevisions)}
      value={selected ? String(selected) : ''}
      disabled={disabled}
      options={[
        { value: '', label: t(($) => $.currentRevision) },
        ...revisions.map((number) => ({
          value: String(number),
          label: t(($) => $.revision, { number }),
        })),
      ]}
      onChange={(value) => onChange(value ? Number(value) : undefined)}
    />
  );
}
