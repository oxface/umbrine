import type { ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';

export function PreparationMaterialGroup({
  isBackup,
  count,
  children,
}: {
  isBackup: boolean;
  count: number;
  children: ReactNode;
}) {
  const { t } = useTranslation('hiring');
  const title = t(
    ($) =>
      $[isBackup ? 'interviewPreparation.backupMaterial' : 'interviewPreparation.plannedMaterial'],
  );
  return (
    <section aria-label={title} className="grid min-w-0 gap-3">
      <div className="flex flex-wrap items-center gap-2">
        <h4 className="m-0 text-sm font-medium">{title}</h4>
        <Badge variant="secondary">{count}</Badge>
      </div>
      <p className="m-0 text-xs text-muted-foreground">
        {t(
          ($) =>
            $[isBackup ? 'interviewPreparation.backupHelp' : 'interviewPreparation.plannedHelp'],
        )}
      </p>
      {count > 0 ? (
        children
      ) : (
        <p className="m-0 text-sm text-muted-foreground">
          {t(
            ($) =>
              $[
                isBackup
                  ? 'interviewPreparation.noBackupMaterial'
                  : 'interviewPreparation.noPlannedMaterial'
              ],
          )}
        </p>
      )}
    </section>
  );
}
