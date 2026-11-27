import { Link } from '@tanstack/react-router';
import { ArrowLeftIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { HandbookDraftEditor } from './HandbookDraftEditor';
import { publicationState } from './presentation';
import { useHandbookCatalogue, useHandbookDraft } from './useHandbookAuthoring';

export function HandbookDraftView({
  organizationSlug,
  pageSlug,
}: {
  organizationSlug: string;
  pageSlug: string;
}) {
  const { t } = useTranslation('handbook');
  const catalogue = useHandbookCatalogue(organizationSlug);
  const editor = useHandbookDraft(organizationSlug, pageSlug);

  return (
    <PageLayout>
      <Link
        to="/organizations/$organizationSlug/handbook/pages"
        params={{ organizationSlug }}
        className="inline-flex min-h-9 items-center gap-2 text-sm text-muted-foreground hover:text-foreground"
      >
        <ArrowLeftIcon aria-hidden="true" className="size-4" />
        {t(($) => $.authoring)}
      </Link>
      <QueryContent state={catalogue} loading={t(($) => $.loading)}>
        {({ canManageDrafts, canPublish }) => (
          <QueryContent state={editor.draft} loading={t(($) => $.loadingPage)}>
            {(page) => (
              <>
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <h1 className="m-0 wrap-break-word">{page.title || t(($) => $.untitled)}</h1>
                  <Badge variant="secondary">{t(($) => $[publicationState(page)])}</Badge>
                </div>
                <HandbookDraftEditor
                  key={`${organizationSlug}/${pageSlug}`}
                  organizationSlug={organizationSlug}
                  page={page}
                  canManageDrafts={canManageDrafts}
                  canPublish={canPublish}
                  editor={editor}
                />
              </>
            )}
          </QueryContent>
        )}
      </QueryContent>
    </PageLayout>
  );
}
