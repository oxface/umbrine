import type { ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { Plan } from './api';

export function RoadmapHeading({
  title,
  state,
  children,
}: Pick<Plan, 'title' | 'state'> & { children?: ReactNode }) {
  const { t } = useTranslation('roadmap');
  return (
    <>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="min-w-0 space-y-2">
          <h2 className="wrap-break-word">{title || t(($) => $.untitledRoadmap)}</h2>
          <Badge variant="secondary">{t(($) => $[state])}</Badge>
        </div>
        {children}
      </div>
      {state === 'closed' && (
        <p className="text-sm text-muted-foreground">{t(($) => $.closedHelp)}</p>
      )}
    </>
  );
}
