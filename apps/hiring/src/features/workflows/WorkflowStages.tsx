import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { Card, CardContent, CardHeader, CardTitle } from '@umbrine/ui/components/card';
import type { WorkflowStage } from './api';

export function WorkflowStages({
  stages,
  current,
  onEditBlueprint,
}: {
  stages: WorkflowStage[];
  current?: number;
  onEditBlueprint?: (stage: number, interview: number) => void;
}) {
  const { t } = useTranslation('hiring');
  return (
    <ol className="m-0 grid list-none gap-3 p-0 sm:grid-cols-2 xl:grid-cols-3">
      {stages.map((stage, index) => (
        <li key={stage.name} aria-current={index === current ? 'step' : undefined}>
          <Card className={index === current ? 'h-full border-primary' : 'h-full'}>
            <CardHeader>
              <div className="flex flex-wrap items-center justify-between gap-2">
                <CardTitle>{stage.name}</CardTitle>
                {index === current && <Badge>{t(($) => $['workflow.current'])}</Badge>}
                {current !== undefined && index < current && (
                  <Badge variant="secondary">{t(($) => $['workflow.completed'])}</Badge>
                )}
              </div>
            </CardHeader>
            <CardContent className="space-y-3 text-sm">
              {stage.interviews.map(
                ({ name, blueprint, requiresLibraryQuestion, requiredAssessorCount }, position) => (
                  <div key={position}>
                    <p className="m-0 font-medium">{name}</p>
                    <p className="m-0 text-muted-foreground">
                      {blueprint.sections.map((section) => section.title).join(' · ')}
                    </p>
                    <p className="m-0 text-muted-foreground">
                      {t(($) => $['workflow.minimumCount'], {
                        count: Number(requiredAssessorCount),
                      })}
                    </p>
                    {requiresLibraryQuestion && (
                      <p className="m-0 text-muted-foreground">
                        {t(($) => $['workflow.libraryQuestionRequired'])}
                      </p>
                    )}
                    {onEditBlueprint && (
                      <Button
                        size="sm"
                        variant="outline"
                        className="mt-2"
                        onClick={() => onEditBlueprint(index, position)}
                      >
                        {t(($) => $['workflow.editBlueprint'])}
                      </Button>
                    )}
                  </div>
                ),
              )}
              <p className="m-0 text-muted-foreground">
                {stage.approverRoles.length
                  ? t(($) => $['workflow.approvalRoles'], { roles: stage.approverRoles.join(', ') })
                  : t(($) => $['workflow.coordinatorDecision'])}
              </p>
            </CardContent>
          </Card>
        </li>
      ))}
    </ol>
  );
}
