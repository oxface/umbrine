import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { PlanningGap } from './planning-gap';

export function GapIndicator({ gap }: { gap: PlanningGap }) {
  const { t } = useTranslation('roadmap');
  return (
    <Badge
      variant={gap.kind === 'below' ? 'outline' : 'secondary'}
      className="h-auto whitespace-normal text-left"
    >
      {gap.kind === 'below'
        ? t(($) => $.belowTarget, { count: gap.distance })
        : gap.kind === 'meets'
          ? t(($) => $.baselineMeetsTarget)
          : gap.kind === 'missing'
            ? t(($) => $.noBaseline)
            : gap.kind === 'revision'
              ? t(($) => $.differentRevision)
              : t(($) => $.comparisonNeeded)}
    </Badge>
  );
}
