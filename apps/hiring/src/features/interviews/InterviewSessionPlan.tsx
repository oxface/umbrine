import { useTranslation } from '@umbrine/i18n';
import { Card, CardHeader, CardTitle, CardContent } from '@umbrine/ui/components/card';
import { Markdown } from '@umbrine/ui/components/markdown';
import type { InterviewSession } from './api';
import { StageHandoffNotes } from '../workflows/StageHandoffNotes';
import { InterviewCriterionDetails, InterviewMaterialDetails } from './InterviewMaterialDetails';

export function InterviewSessionPlan({ session }: { session: InterviewSession }) {
  const { t } = useTranslation('hiring');
  return (
    <div className="grid gap-6">
      <p className="m-0 text-sm text-muted-foreground">
        {t(($) => $['interviews.snapshotHelp'], { version: session.preparationVersion })}
      </p>
      <StageHandoffNotes handoffs={session.stageHandoffs ?? []} />
      {session.sharedContext && (
        <Card>
          <CardHeader>
            <CardTitle>{t(($) => $['interviews.sharedContext'])}</CardTitle>
          </CardHeader>
          <CardContent>
            <Markdown>{session.sharedContext}</Markdown>
          </CardContent>
        </Card>
      )}
      {session.sections.map((section) => (
        <Card key={section.key}>
          <CardHeader>
            <CardTitle>
              {section.title}
              {section.minutes != null && (
                <span className="ml-3 text-sm font-normal text-muted-foreground">
                  {t(($) => $['interviews.minutes'], { count: Number(section.minutes) })}
                </span>
              )}
            </CardTitle>
          </CardHeader>
          <CardContent className="grid gap-5">
            <Markdown>{section.objective}</Markdown>
            <p className="m-0 text-sm text-muted-foreground">
              {section.responsibility}
              {section.participantIds.length
                ? ` · ${section.participantIds
                    .map(
                      (id) =>
                        session.participants.find((person) => person.personId === id)?.displayName,
                    )
                    .filter(Boolean)
                    .join(', ')}`
                : ''}
            </p>
            {section.deliveryNotes && <Markdown>{section.deliveryNotes}</Markdown>}
            {session.criteria
              .filter((criterion) => section.criterionSlugs.includes(criterion.slug))
              .map((criterion) => (
                <InterviewCriterionDetails key={criterion.slug} criterion={criterion} />
              ))}
            {section.materials.map((material) => (
              <section key={material.slug} className="grid gap-3 rounded-lg bg-muted p-4">
                <h3 className="m-0 text-base font-semibold">{material.content.text.name}</h3>
                <p className="m-0 text-xs text-muted-foreground">
                  {
                    session.participants.find((person) => person.personId === material.personId)
                      ?.displayName
                  }
                  {material.isBackup ? ` · ${t(($) => $['interviews.backup'])}` : ''}
                </p>
                <InterviewMaterialDetails session={session} material={material} />
              </section>
            ))}
          </CardContent>
        </Card>
      ))}
    </div>
  );
}
