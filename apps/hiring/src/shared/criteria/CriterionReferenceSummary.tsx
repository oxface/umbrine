import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { components } from '@umbrine/api-client/schema';
import { CriterionRevisionNotice } from './CriterionRevisionNotice';

export function CriterionReferenceSummary({
  organizationSlug,
  reference,
  revision,
  criterion,
  name,
}: {
  organizationSlug: string;
  reference: { criterionSlug: string; revision: number | string };
  revision: components['schemas']['CriterionRevision'];
  criterion?: components['schemas']['CriterionDetail'];
  name: string;
}) {
  const { t } = useTranslation('hiring');
  return (
    <div className="grid min-w-0 gap-2">
      <Link
        className="wrap-break-word font-medium underline underline-offset-4"
        to={
          revision.isPublished
            ? '/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber'
            : '/organizations/$organizationSlug/criteria/$criterionSlug'
        }
        params={
          revision.isPublished
            ? {
                organizationSlug,
                criterionSlug: reference.criterionSlug,
                revisionNumber: String(reference.revision),
              }
            : { organizationSlug, criterionSlug: reference.criterionSlug }
        }
      >
        {name}
      </Link>
      <div className="flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
        <span>{t(($) => $['revision'], { number: reference.revision })}</span>
        <Badge variant="secondary">
          {revision.isPublished ? t(($) => $['types.published']) : t(($) => $['draft'])}
        </Badge>
      </div>
      <CriterionRevisionNotice
        organizationSlug={organizationSlug}
        selectedRevision={reference.revision}
        criterion={criterion}
      />
    </div>
  );
}
