import { useTranslation } from '@umbrine/i18n';

export function UnavailableTask() {
  const { t } = useTranslation('employee');
  return <p role="status">{t(($) => $.unavailableTask)}</p>;
}
