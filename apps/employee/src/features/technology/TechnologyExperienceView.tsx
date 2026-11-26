import { useState } from 'react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from '@umbrine/ui/components/alert-dialog';
import type { TechnologyExperience } from './api';
import { TechnologyExperienceForm } from './TechnologyExperienceForm';
import { useTechnologyExperience } from './useTechnologyExperience';

export function TechnologyExperienceView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('employee');
  const locale = useLocale();
  const { entries, save, remove } = useTechnologyExperience(organizationSlug);
  const [editor, setEditor] = useState<TechnologyExperience | 'new' | null>(null);
  const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });

  return (
    <PageLayout>
      <header className="grid gap-2">
        <h1 className="m-0">{t(($) => $['technology.title'])}</h1>
        <p className="m-0 text-muted-foreground">{t(($) => $['technology.discoveryHelp'])}</p>
      </header>
      <QueryContent state={entries} loading={t(($) => $['technology.loading'])}>
        {(items) => (
          <div className="grid max-w-3xl gap-4">
            {editor === null ? (
              <Button
                className="w-fit"
                onClick={() => {
                  save.reset();
                  setEditor('new');
                }}
              >
                {t(($) => $['technology.add'])}
              </Button>
            ) : (
              <TechnologyExperienceForm
                key={editor === 'new' ? editor : editor.id}
                entry={editor === 'new' ? null : editor}
                pending={save.isPending}
                error={save.error}
                close={() => setEditor(null)}
                save={async (body) => {
                  await save.mutateAsync({ id: editor === 'new' ? undefined : editor.id, body });
                  setEditor(null);
                }}
              />
            )}
            <ErrorMessage error={remove.error} />
            {items.length === 0 && editor === null && (
              <p className="m-0 text-muted-foreground">{t(($) => $['technology.empty'])}</p>
            )}
            {items.length > 0 && (
              <ul className="m-0 grid list-none gap-3 p-0">
                {items.map((entry) => (
                  <li
                    key={entry.id}
                    className="grid gap-2 rounded-xl border border-border bg-card p-4"
                  >
                    <h2 className="m-0 text-base font-semibold wrap-break-word">
                      {entry.technologies.join(', ')}
                    </h2>
                    <p className="m-0 wrap-break-word whitespace-pre-wrap">{entry.activity}</p>
                    <p className="m-0 text-sm text-muted-foreground wrap-break-word">
                      {[
                        entry.deploymentContext,
                        entry.provider,
                        t(($) => $['technology.usedOn'], {
                          date: date.format(new Date(entry.lastUsedOn)),
                        }),
                      ]
                        .filter(Boolean)
                        .join(' · ')}
                    </p>
                    <div className="flex flex-wrap gap-2">
                      <Button
                        size="sm"
                        variant="outline"
                        disabled={editor !== null || remove.isPending}
                        onClick={() => {
                          save.reset();
                          setEditor(entry);
                        }}
                      >
                        {t(($) => $['technology.edit'])}
                      </Button>
                      <AlertDialog>
                        <AlertDialogTrigger
                          render={
                            <Button
                              size="sm"
                              variant="outline"
                              aria-label={t(($) => $['technology.removeEntry'], {
                                technologies: entry.technologies.join(', '),
                              })}
                              disabled={editor !== null || remove.isPending}
                            />
                          }
                        >
                          {t(($) => $['technology.remove'])}
                        </AlertDialogTrigger>
                        <AlertDialogContent>
                          <AlertDialogHeader>
                            <AlertDialogTitle>
                              {t(($) => $['technology.removeTitle'])}
                            </AlertDialogTitle>
                            <AlertDialogDescription>
                              {t(($) => $['technology.removeDescription'])}
                            </AlertDialogDescription>
                          </AlertDialogHeader>
                          <AlertDialogFooter>
                            <AlertDialogCancel>
                              {t(($) => $['technology.cancel'])}
                            </AlertDialogCancel>
                            <AlertDialogAction
                              variant="destructive"
                              onClick={() => remove.mutate(entry)}
                            >
                              {t(($) => $['technology.remove'])}
                            </AlertDialogAction>
                          </AlertDialogFooter>
                        </AlertDialogContent>
                      </AlertDialog>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </div>
        )}
      </QueryContent>
    </PageLayout>
  );
}
