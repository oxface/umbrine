import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { TextField } from '@umbrine/ui/components/text-field';
export function ExperienceThreshold({
  value,
  disabled,
  onChange,
}: {
  value: number | string | null;
  disabled: boolean;
  onChange: (value: number | null) => void;
}) {
  const { t } = useTranslation('growth');
  const [text, setText] = useState(value === null ? '' : String(value));
  const [previousValue, setPreviousValue] = useState(value);
  if (value !== previousValue) {
    setPreviousValue(value);
    // Keep an intermediate decimal when it represents the same business value.
    if (value === null ? text !== '' : text === '' || Number(text) !== Number(value))
      setText(value === null ? '' : String(value));
  }
  return (
    <TextField
      label={t(($) => $.xp)}
      type="number"
      min="0"
      max="1000000"
      step="0.0001"
      value={text}
      disabled={disabled}
      onChange={(next) => {
        setText(next);
        if (next === '') onChange(null);
        else if (Number.isFinite(Number(next))) onChange(Number(next));
      }}
    />
  );
}
