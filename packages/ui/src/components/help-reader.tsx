import { useEffect, useRef, useState, type ReactNode } from 'react';
import { ArrowLeftIcon, BookOpenIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Markdown } from './markdown';
import { TextField } from './text-field';
import { FieldSelect } from './field-select';
import { remarkHelpDocument, type HelpArticle } from '../lib/help-document';

type HelpDestination = {
  articleId?: string;
  sectionId?: string;
  children: ReactNode;
  className?: string;
};

export function HelpReader({
  articles,
  articleId,
  hash,
  renderLink,
  categoryLabels,
}: {
  articles: HelpArticle[];
  articleId?: string;
  hash?: string;
  renderLink: (destination: HelpDestination) => ReactNode;
  categoryLabels?: Record<string, string>;
}) {
  const { t } = useTranslation('common');
  const [search, setSearch] = useState('');
  const [category, setCategory] = useState('');
  const article = articles.find((candidate) => candidate.id === articleId);
  const documentRef = useRef<HTMLDivElement>(null);
  const sectionId = hash?.replace(/^#/, '');
  const heading = article?.headings.find(
    (candidate) => candidate.id === sectionId || encodeURIComponent(candidate.id) === sectionId,
  );
  useEffect(() => {
    if (!heading) return;
    const target = document.getElementById(heading.id);
    if (target && documentRef.current?.contains(target)) target.scrollIntoView({ block: 'start' });
  }, [articleId, heading]);

  if (article) {
    return (
      <div className="mx-auto max-w-4xl space-y-6">
        {renderLink({
          children: (
            <>
              <ArrowLeftIcon aria-hidden="true" className="size-4" />
              {t(($) => $['help.allGuides'])}
            </>
          ),
          className:
            'inline-flex items-center gap-2 text-sm text-muted-foreground hover:text-foreground',
        })}
        <h1>{article.title}</h1>
        {!!article.headings.length && (
          <nav
            aria-label={t(($) => $['help.contents'])}
            className="space-y-2 rounded-xl border border-border bg-card p-4"
          >
            <h2 className="mb-2 text-sm">{t(($) => $['help.contents'])}</h2>
            <ul className="space-y-2 text-sm">
              {article.headings.map((entry) => (
                <li key={entry.id} className={entry.depth > 2 ? 'pl-4' : undefined}>
                  {renderLink({
                    articleId: article.id,
                    sectionId: entry.id,
                    children: entry.text,
                    className: 'text-primary underline-offset-4 hover:underline',
                  })}
                </li>
              ))}
            </ul>
          </nav>
        )}
        {sectionId && !heading && <p role="status">{t(($) => $['help.sectionMissing'])}</p>}
        <div ref={documentRef}>
          <Markdown
            className="[&_h2]:scroll-mt-6 [&_h3]:scroll-mt-6"
            remarkPlugins={[remarkHelpDocument]}
          >
            {article.source}
          </Markdown>
        </div>
      </div>
    );
  }

  const terms = search.trim().toLocaleLowerCase();
  const visible = articles.filter(
    (candidate) =>
      (!category || candidate.id.split('/')[0] === category) &&
      `${candidate.title} ${candidate.source}`.toLocaleLowerCase().includes(terms),
  );
  return (
    <div className="mx-auto max-w-5xl space-y-6">
      <div>
        <h1>{t(($) => $['help.title'])}</h1>
        <p>{t(($) => $['help.description'])}</p>
      </div>
      {articleId && <p role="status">{t(($) => $['help.articleMissing'])}</p>}
      <TextField label={t(($) => $['help.search'])} value={search} onChange={setSearch} />
      {categoryLabels && (
        <FieldSelect
          label={t(($) => $['help.category'])}
          value={category}
          onChange={setCategory}
          options={[
            { value: '', label: t(($) => $['help.allTopics']) },
            ...Array.from(new Set(articles.map((entry) => entry.id.split('/')[0]))).map((id) => ({
              value: id,
              label: categoryLabels[id] ?? id,
            })),
          ]}
        />
      )}
      <nav aria-label={t(($) => $['help.guides'])} className="grid gap-4 sm:grid-cols-2">
        {visible.map((entry) =>
          renderLink({
            articleId: entry.id,
            className:
              'block rounded-xl border border-border bg-card p-5 transition-colors hover:bg-muted',
            children: (
              <>
                <h2 className="flex items-center gap-2">
                  <BookOpenIcon aria-hidden="true" className="size-4 shrink-0" />
                  {entry.title}
                </h2>
                <p className="mb-0 text-sm">{entry.description}</p>
              </>
            ),
          }),
        )}
      </nav>
      {!visible.length && <p role="status">{t(($) => $['help.noResults'])}</p>}
    </div>
  );
}
