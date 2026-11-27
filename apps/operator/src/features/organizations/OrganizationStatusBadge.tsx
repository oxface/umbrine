import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';

export function OrganizationStatusBadge({ active }: { active: boolean }) {
  const { t } = useTranslation('operator');
  return (
    <Badge variant={active ? 'secondary' : 'destructive'}>
      {t(($) => (active ? $.organizationActive : $.organizationSuspended))}
    </Badge>
  );
}
