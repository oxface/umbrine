import { Link } from '@tanstack/react-router';
import { CalendarDaysIcon, FileTextIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import type { HandbookPageSummary } from './api';

export function HandbookPageIndex({
  organizationSlug,
  pages,
  compact = false,
}: {
  organizationSlug: string;
  pages: HandbookPageSummary[];
  compact?: boolean;
}) {
  const { t } = useTranslation('handbook');
  const { t: employeeText } = useTranslation('employee');
  const sections = new Map<string, HandbookPageSummary[]>();
  for (const page of pages) {
    const entries = sections.get(page.section);
    if (entries) entries.push(page);
    else sections.set(page.section, [page]);
  }
  return (
    <nav aria-label={t(($) => $.pageNavigation)} className="space-y-4">
      <Link
        to="/organizations/$organizationSlug/handbook/calendar"
        params={{ organizationSlug }}
        className="flex min-h-11 items-center gap-2 rounded-xl border border-border bg-card px-4 py-2 text-sm font-medium hover:bg-accent"
      >
        <CalendarDaysIcon aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />
        {employeeText(($) => $['handbook.calendar.title'])}
      </Link>
      {pages.length === 0 ? (
        <p className="text-muted-foreground">{t(($) => $.emptyPublished)}</p>
      ) : (
        <div className={compact ? 'space-y-4' : 'grid items-start gap-4 md:grid-cols-2'}>
          {Array.from(sections, ([section, entries]) => (
            <section
              key={section}
              className="min-w-0 rounded-xl border border-border bg-card px-4 py-3"
            >
              <h2 className="mb-2 text-sm font-semibold wrap-break-word">{section}</h2>
              <ul className="m-0 list-none space-y-1 p-0">
                {entries.map((page) => (
                  <li key={page.slug}>
                    <Link
                      to="/organizations/$organizationSlug/handbook/pages/$pageSlug"
                      params={{ organizationSlug, pageSlug: page.slug }}
                      className="flex min-h-9 items-center gap-2 rounded-md px-2 py-1 text-sm wrap-break-word hover:bg-accent aria-[current=page]:bg-accent aria-[current=page]:font-medium aria-[current=page]:text-accent-foreground"
                    >
                      <FileTextIcon
                        aria-hidden="true"
                        className="size-4 shrink-0 text-muted-foreground"
                      />
                      <span className="min-w-0">{page.title}</span>
                    </Link>
                  </li>
                ))}
              </ul>
            </section>
          ))}
        </div>
      )}
    </nav>
  );
}
