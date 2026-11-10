import type { ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent, CardHeader, CardTitle } from '@umbrine/ui/components/card';
import type { InterviewSession } from './api';
import type { InterviewFocus } from './interview-workspace';

/** Private review/capture, deliberately separate from the future assessed report and submission. */
export function InterviewNotesReview({
  session,
  generalNotes,
  notes,
}: {
  session: InterviewSession;
  generalNotes: ReactNode;
  notes: (focus: InterviewFocus | null, label: string) => ReactNode;
}) {
  const { t } = useTranslation('hiring');
  return (
    <div className="grid min-h-0 content-start gap-5 overflow-y-auto overscroll-contain">
      <p className="m-0 text-sm text-muted-foreground">
        {t(($) => $['interviews.notesReviewHelp'])}
      </p>
      <Card>
        <CardHeader>
          <CardTitle>{t(($) => $['interviews.generalNotes'])}</CardTitle>
        </CardHeader>
        <CardContent>
          {generalNotes}
          {notes(
            null,
            t(($) => $['interviews.otherObservations']),
          )}
        </CardContent>
      </Card>
      {session.sections.map((section) => (
        <Card key={section.key}>
          <CardHeader>
            <CardTitle>{section.title}</CardTitle>
          </CardHeader>
          <CardContent className="grid gap-6">
            {notes(
              { sectionKey: section.key, materialSlug: null },
              t(($) => $['interviews.sectionNotes']),
            )}
            {section.materials.map((material) => (
              <section key={material.slug} className="grid gap-3 border-t border-border pt-4">
                <h3 className="m-0 font-medium">{material.content.text.name}</h3>
                {notes(
                  { sectionKey: section.key, materialSlug: material.slug },
                  t(($) => $['interviews.questionNotes']),
                )}
              </section>
            ))}
          </CardContent>
        </Card>
      ))}
    </div>
  );
}
