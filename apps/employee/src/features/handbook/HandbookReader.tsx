import { useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { ArrowLeftIcon } from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { Markdown } from '@umbrine/ui/components/markdown';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { HandbookPageIndex } from './HandbookPageIndex';
import { handbookApi } from './api';

export function HandbookReader({
  organizationSlug,
  pageSlug,
}: {
  organizationSlug: string;
  pageSlug?: string;
}) {
  const { t } = useTranslation('handbook');
  const account = useAccount();
  const pages = useQuery({
    queryKey: ['handbook', account.user.id, organizationSlug],
    queryFn: () => handbookApi.pages(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });

  return (
    <div className="space-y-6">
      {pageSlug ? (
        <Link
          to="/organizations/$organizationSlug/handbook/pages"
          params={{ organizationSlug }}
          className="inline-flex min-h-9 items-center gap-2 text-sm text-muted-foreground hover:text-foreground"
        >
          <ArrowLeftIcon aria-hidden="true" className="size-4" />
          {t(($) => $.heading)}
        </Link>
      ) : (
        <h1 className="m-0">{t(($) => $.heading)}</h1>
      )}
      <div
        className={
          pageSlug ? 'grid items-start gap-6 lg:grid-cols-[15rem_minmax(0,1fr)]' : undefined
        }
      >
        <div className={pageSlug ? 'hidden min-w-0 lg:block' : undefined}>
          <QueryContent state={pages} loading={t(($) => $.loading)}>
            {(items) => (
              <HandbookPageIndex
                organizationSlug={organizationSlug}
                pages={items}
                compact={!!pageSlug}
              />
            )}
          </QueryContent>
        </div>
        {pageSlug && (
          <PublishedPage key={pageSlug} organizationSlug={organizationSlug} pageSlug={pageSlug} />
        )}
      </div>
    </div>
  );
}

function PublishedPage({
  organizationSlug,
  pageSlug,
}: {
  organizationSlug: string;
  pageSlug: string;
}) {
  const { t } = useTranslation('handbook');
  const account = useAccount();
  const page = useQuery({
    queryKey: ['handbook', account.user.id, organizationSlug, pageSlug],
    queryFn: () => handbookApi.page(organizationSlug, pageSlug),
    meta: { errorDisplay: 'inline' },
  });

  return (
    <QueryContent state={page} loading={t(($) => $.loadingPage)}>
      {(item) => (
        <Card className="min-w-0" role="article">
          <CardHeader>
            <p className="m-0 text-sm font-medium text-muted-foreground wrap-break-word">
              {item.section}
            </p>
            <h1 className="m-0 wrap-break-word">{item.title}</h1>
          </CardHeader>
          <CardContent>
            <Markdown className="max-w-3xl">{item.markdown}</Markdown>
          </CardContent>
        </Card>
      )}
    </QueryContent>
  );
}
