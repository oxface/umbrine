import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import type { Criterion } from '@/features/criteria/api';

export function CriterionRevisionNotice({
  organizationSlug,
  selectedRevision,
  criterion,
}: {
  organizationSlug: string;
  selectedRevision: number | string;
  criterion?: Criterion;
}) {
  const { t } = useTranslation('hiring');
  const published = criterion?.published;
  const draft = criterion?.draft;
  const hasPublished = published && Number(published.number) > Number(selectedRevision);
  const hasDraft = draft && Number(draft.number) > Number(selectedRevision);
  if (!criterion || (!hasPublished && !hasDraft)) return null;
  return (
    <aside className="grid gap-2 rounded-lg border border-border bg-muted p-3 text-sm">
      {hasPublished && (
        <p className="m-0 text-foreground">
          {t(($) => $['criterion.newerPublished'], { number: published.number })}{' '}
          <Link
            to="/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber"
            params={{
              organizationSlug,
              criterionSlug: criterion.slug,
              revisionNumber: String(published.number),
            }}
            className="font-medium underline underline-offset-4"
          >
            {t(($) => $['criterion.viewRevision'])}
          </Link>
        </p>
      )}
      {hasDraft && (
        <p className="m-0 text-muted-foreground">
          {t(($) => $['criterion.newerDraft'], { number: draft.number })}{' '}
          <Link
            to="/organizations/$organizationSlug/criteria/$criterionSlug"
            params={{ organizationSlug, criterionSlug: criterion.slug }}
            className="font-medium underline underline-offset-4"
          >
            {t(($) => $['criterion.viewDraft'])}
          </Link>
        </p>
      )}
    </aside>
  );
}
