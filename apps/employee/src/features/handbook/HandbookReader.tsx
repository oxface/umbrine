import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { Markdown } from '@umbrine/ui/components/markdown';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { handbookApi } from './api';

export function HandbookReader({
  organizationSlug,
  pageSlug,
}: {
  organizationSlug: string;
  pageSlug: string;
}) {
  const { t } = useTranslation('handbook');
  const { user } = useAccount();
  const page = useQuery({
    queryKey: ['handbook', user.id, organizationSlug, pageSlug],
    queryFn: () => handbookApi.page(organizationSlug, pageSlug),
    meta: { errorDisplay: 'inline' },
  });

  return (
    <QueryContent state={page} loading={t(($) => $.loadingPage)}>
      {(item) => (
        <article className="min-w-0">
          <PageLayout>
            <h1 className="m-0 wrap-break-word">{item.title}</h1>
            <Card>
              <CardContent>
                <Markdown className="max-w-3xl">{item.markdown}</Markdown>
              </CardContent>
            </Card>
          </PageLayout>
        </article>
      )}
    </QueryContent>
  );
}
