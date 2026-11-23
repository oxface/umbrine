import { useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { CalendarDaysIcon, FileTextIcon } from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { handbookApi, type HandbookPageSummary } from './api';

const linkStyles =
  'flex min-h-11 min-w-0 items-center gap-2 rounded-lg px-3 py-2 text-sm outline-none hover:bg-accent focus-visible:ring-2 focus-visible:ring-ring aria-[current=page]:bg-accent aria-[current=page]:font-semibold aria-[current=page]:text-accent-foreground';

export function HandbookNavigation({
  organizationSlug,
  onSelect,
}: {
  organizationSlug: string;
  onSelect?: () => void;
}) {
  const { t } = useTranslation('handbook');
  const { t: employeeText } = useTranslation('employee');
  const { user } = useAccount();
  const pages = useQuery({
    queryKey: ['handbook', user.id, organizationSlug],
    queryFn: () => handbookApi.pages(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });

  return (
    <nav aria-label={t(($) => $.pageNavigation)} className="grid min-w-0 gap-3">
      <Link
        to="/organizations/$organizationSlug/handbook/calendar"
        params={{ organizationSlug }}
        activeOptions={{ exact: true, includeSearch: false }}
        onClick={onSelect}
        className={linkStyles}
      >
        <CalendarDaysIcon aria-hidden="true" className="size-4 shrink-0" />
        <span className="min-w-0 wrap-break-word">
          {employeeText(($) => $['handbook.calendar.title'])}
        </span>
      </Link>
      <QueryContent state={pages} loading={t(($) => $.loading)}>
        {(items) => (
          <PageLinks organizationSlug={organizationSlug} pages={items} onSelect={onSelect} />
        )}
      </QueryContent>
    </nav>
  );
}

function PageLinks({
  organizationSlug,
  pages,
  onSelect,
}: {
  organizationSlug: string;
  pages: HandbookPageSummary[];
  onSelect?: () => void;
}) {
  const { t } = useTranslation('handbook');
  if (pages.length === 0) {
    return <p className="m-0 px-3 text-sm text-muted-foreground">{t(($) => $.emptyPublished)}</p>;
  }

  const sections = new Map<string, HandbookPageSummary[]>();
  for (const page of pages) {
    const entries = sections.get(page.section);
    if (entries) entries.push(page);
    else sections.set(page.section, [page]);
  }

  return Array.from(sections, ([section, entries]) => (
    <section key={section} className="min-w-0 border-t border-border pt-2">
      <h2 className="m-0 px-3 py-1 text-sm font-semibold text-muted-foreground wrap-break-word">
        {section}
      </h2>
      <ul className="m-0 list-none p-0">
        {entries.map((page) => (
          <li key={page.slug}>
            <Link
              to="/organizations/$organizationSlug/handbook/pages/$pageSlug"
              params={{ organizationSlug, pageSlug: page.slug }}
              activeOptions={{ exact: true }}
              onClick={onSelect}
              className={linkStyles}
            >
              <FileTextIcon aria-hidden="true" className="size-4 shrink-0" />
              <span className="min-w-0 wrap-break-word">{page.title}</span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  ));
}
