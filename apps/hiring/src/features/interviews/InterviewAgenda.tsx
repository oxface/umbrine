import { useState } from 'react';
import { FilePenLineIcon, BookOpenIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { Badge } from '@umbrine/ui/components/badge';
import type { InterviewEvidence, InterviewSession } from './api';
import type { InterviewAgendaEntry } from './interview-workspace';
import { notesForInterviewFocus } from './interview-workspace';

export function InterviewAgenda({
  session,
  entries,
  currentKey,
  evidence,
  onSelect,
}: {
  session: InterviewSession;
  entries: InterviewAgendaEntry[];
  currentKey?: string;
  evidence: readonly InterviewEvidence[];
  onSelect: (entry: InterviewAgendaEntry) => void;
}) {
  const { t } = useTranslation('hiring');
  const [search, setSearch] = useState('');
  const term = search.trim().toLocaleLowerCase();
  const visible = entries.filter((entry) =>
    [
      entry.section.title,
      entry.material?.content.text.name,
      entry.material?.content.text.prompt,
      ...session.criteria
        .filter((criterion) => entry.section.criterionSlugs.includes(criterion.slug))
        .map((criterion) => criterion.content.name),
    ]
      .join(' ')
      .toLocaleLowerCase()
      .includes(term),
  );
  return (
    <div className="grid min-w-0 gap-5">
      <TextField
        label={t(($) => $['interviews.findQuestion'])}
        value={search}
        onChange={setSearch}
      />
      <nav aria-label={t(($) => $['interviews.agenda'])} className="grid gap-5">
        {session.sections.map((section) => {
          const items = visible.filter((entry) => entry.section.key === section.key);
          if (!items.length) return null;
          const overview = entries.find(
            (entry) => entry.section.key === section.key && !entry.material,
          );
          return (
            <section key={section.key} className="grid gap-2">
              <Button
                variant={currentKey === overview?.key ? 'secondary' : 'ghost'}
                className="h-auto min-h-11 w-full justify-start gap-2 px-2 py-3 text-left whitespace-normal"
                aria-current={currentKey === overview?.key ? 'step' : undefined}
                onClick={() => {
                  if (overview) onSelect(overview);
                }}
              >
                <span className="min-w-0 flex-1 font-semibold">{section.title}</span>
                {notesForInterviewFocus(evidence, {
                  sectionKey: section.key,
                  materialSlug: null,
                }).some((note) => note.text.trim()) && (
                  <FilePenLineIcon
                    aria-label={t(($) => $['interviews.hasNotes'])}
                    className="shrink-0 text-primary"
                  />
                )}
                {section.minutes != null && (
                  <span className="shrink-0 text-xs font-normal text-muted-foreground">
                    {t(($) => $['interviews.minutes'], { count: Number(section.minutes) })}
                  </span>
                )}
              </Button>
              {items
                .filter((entry) => entry.material)
                .map((entry) => {
                  const hasNotes = notesForInterviewFocus(evidence, entry.focus).some((note) =>
                    note.text.trim(),
                  );
                  return (
                    <Button
                      key={entry.key}
                      variant={currentKey === entry.key ? 'secondary' : 'ghost'}
                      className="h-auto min-h-11 w-full justify-start gap-2 px-2 py-3 text-left whitespace-normal"
                      aria-current={currentKey === entry.key ? 'step' : undefined}
                      onClick={() => onSelect(entry)}
                    >
                      <BookOpenIcon aria-hidden="true" className="shrink-0 self-start" />
                      <span className="grid min-w-0 flex-1 gap-1">
                        <span className="wrap-break-word">
                          {entry.material?.content.text.name ??
                            t(($) => $['interviews.sectionOverview'])}
                        </span>
                        {entry.material && (
                          <span className="flex flex-wrap gap-2 text-xs font-normal text-muted-foreground">
                            {(entry.material.plannedMinutes ??
                              entry.material.content.text.estimatedMinutes) != null && (
                              <span>
                                {t(($) => $['interviews.minutes'], {
                                  count: Number(
                                    entry.material.plannedMinutes ??
                                      entry.material.content.text.estimatedMinutes,
                                  ),
                                })}
                              </span>
                            )}
                            <span>
                              {
                                session.participants.find(
                                  (person) => person.personId === entry.material!.personId,
                                )?.displayName
                              }
                            </span>
                            {entry.material.isBackup && (
                              <Badge variant="outline">{t(($) => $['interviews.backup'])}</Badge>
                            )}
                          </span>
                        )}
                      </span>
                      {hasNotes && (
                        <FilePenLineIcon
                          className="shrink-0 text-primary"
                          aria-label={t(($) => $['interviews.hasNotes'])}
                        />
                      )}
                    </Button>
                  );
                })}
            </section>
          );
        })}
        {!visible.length && (
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['interviews.noQuestions'])}
          </p>
        )}
      </nav>
    </div>
  );
}
