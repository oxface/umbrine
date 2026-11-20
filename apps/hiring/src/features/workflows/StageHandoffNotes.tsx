import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent, CardHeader, CardTitle } from '@umbrine/ui/components/card';
import { Markdown } from '@umbrine/ui/components/markdown';
import type { components } from '@umbrine/api-client/schema';

export function StageHandoffNotes({
  handoffs,
}: {
  handoffs: components['schemas']['HiringStageHandoff'][];
}) {
  const { t } = useTranslation('hiring');
  if (!handoffs.length) return null;

  return (
    <Card>
      <CardHeader>
        <CardTitle>{t(($) => $['workflow.previousStageNotes'])}</CardTitle>
      </CardHeader>
      <CardContent className="grid gap-3">
        {handoffs.map((handoff, position) => (
          <section key={position}>
            <h3 className="m-0 text-sm font-medium">{handoff.stageName}</h3>
            <Markdown>{handoff.notes}</Markdown>
          </section>
        ))}
      </CardContent>
    </Card>
  );
}
